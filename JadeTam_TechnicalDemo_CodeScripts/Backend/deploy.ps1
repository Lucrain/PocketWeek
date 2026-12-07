# Deploys the Pocket Week metrics backend with the AWS CLI (Singapore region).
# DynamoDB table + Lambda + HTTP API + S3 dashboard. Run after "aws login".
$ErrorActionPreference = "Stop"
$region = "ap-southeast-1"
$name = "PocketWeekMetrics"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$account = (aws sts get-caller-identity --query Account --output text)

# 1. DynamoDB table
aws dynamodb create-table --table-name $name --attribute-definitions AttributeName=id,AttributeType=S `
    --key-schema AttributeName=id,KeyType=HASH --billing-mode PAY_PER_REQUEST --region $region | Out-Null
aws dynamodb wait table-exists --table-name $name --region $region

# 2. Role for the Lambda (basic logs + DynamoDB)
$trust = '{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":{"Service":"lambda.amazonaws.com"},"Action":"sts:AssumeRole"}]}'
$trustFile = Join-Path $env:TEMP "pw-trust.json"; Set-Content -Path $trustFile -Value $trust -Encoding ascii
$roleArn = (aws iam create-role --role-name "$name-role" --assume-role-policy-document "file://$trustFile" --query Role.Arn --output text)
aws iam attach-role-policy --role-name "$name-role" --policy-arn arn:aws:iam::aws:policy/service-role/AWSLambdaBasicExecutionRole
aws iam attach-role-policy --role-name "$name-role" --policy-arn arn:aws:iam::aws:policy/AmazonDynamoDBFullAccess
Start-Sleep -Seconds 10   # IAM roles take a few seconds to be usable

# 3. Lambda
$zip = Join-Path $env:TEMP "pw-lambda.zip"
Compress-Archive -Path (Join-Path $here "lambda_function.py") -DestinationPath $zip -Force
$fnArn = (aws lambda create-function --function-name $name --runtime python3.12 --handler lambda_function.lambda_handler `
    --role $roleArn --zip-file "fileb://$zip" --region $region --query FunctionArn --output text)
aws lambda wait function-active --function-name $name --region $region

# 4. HTTP API with GET and POST /metrics
$apiId = (aws apigatewayv2 create-api --name PocketWeekAPI --protocol-type HTTP --region $region --query ApiId --output text)
$integ = (aws apigatewayv2 create-integration --api-id $apiId --integration-type AWS_PROXY --integration-uri $fnArn `
    --payload-format-version 2.0 --region $region --query IntegrationId --output text)
foreach ($route in @("GET /metrics", "POST /metrics", "OPTIONS /metrics")) {
    aws apigatewayv2 create-route --api-id $apiId --route-key $route --target "integrations/$integ" --region $region | Out-Null
}
aws apigatewayv2 create-stage --api-id $apiId --stage-name '$default' --auto-deploy --region $region | Out-Null
aws lambda add-permission --function-name $name --statement-id api-invoke --action lambda:InvokeFunction `
    --principal apigateway.amazonaws.com --source-arn "arn:aws:execute-api:${region}:${account}:${apiId}/*" --region $region | Out-Null
$apiUrl = "https://$apiId.execute-api.$region.amazonaws.com/metrics"

# 5. Dashboard on S3 (public static website)
$bucket = "pocketweek-dashboard-$account"
aws s3api create-bucket --bucket $bucket --region $region --create-bucket-configuration LocationConstraint=$region | Out-Null
aws s3api put-public-access-block --bucket $bucket --public-access-block-configuration BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=false,RestrictPublicBuckets=false
$policy = '{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":"*","Action":"s3:GetObject","Resource":"arn:aws:s3:::' + $bucket + '/*"}]}'
$policyFile = Join-Path $env:TEMP "pw-policy.json"; Set-Content -Path $policyFile -Value $policy -Encoding ascii
aws s3api put-bucket-policy --bucket $bucket --policy "file://$policyFile"
aws s3 website "s3://$bucket" --index-document index.html
$html = (Get-Content (Join-Path $here "index.html") -Raw) -replace 'https://YOUR-API-ID\.execute-api\.ap-southeast-1\.amazonaws\.com/metrics', $apiUrl
$htmlFile = Join-Path $here "index.live.html"; Set-Content -Path $htmlFile -Value $html -Encoding utf8
aws s3 cp $htmlFile "s3://$bucket/index.html" --content-type "text/html" | Out-Null

Write-Output "API_URL=$apiUrl"
Write-Output "DASHBOARD=http://$bucket.s3-website-$region.amazonaws.com"
