# Pocket Week – Jade Tam

A short swipe-card game about a school day of spending choices (Money and Mood), made in Unity 6 for the MAGES game dev test.

## What's in this repo

| Folder / file | What it is |
|---|---|
| `JadeTam_PresentationSlides/` | The slides, in both PPTX and PDF |
| `JadeTam_TechnicalDemo_Playable.zip` | The technical demo. Unzip it and run **PocketWeek.exe** (Windows) |
| `JadeTam_TechnicalDemo_CodeScripts/` | The full Unity project with all my code, plus the `Backend` folder for the local dashboard |
| `JadeTam_TechnicalDemo_Video.mp4` | A recording of the demo |

## Game demo

Download `JadeTam_TechnicalDemo_Playable.zip`, unzip it and run **PocketWeek.exe**.

## Local dashboard (simulating AWS)

It's in `JadeTam_TechnicalDemo_CodeScripts`.

* Click into the `Backend` folder in File Explorer
* In the address bar, delete the address and type `powershell`, press Enter
* In PowerShell, type `python local_server.py`
* You should see `Dashboard: http://localhost:8000`
* Keep the window open and open the link in a browser.
* Now if you finish the demo, the metrics board should update with information about the run.

## The code

* **Game scripts:** `JadeTam_TechnicalDemo_CodeScripts/Assets/Scripts`
* **Backend:** `JadeTam_TechnicalDemo_CodeScripts/Backend`
  * `local_server.py` runs the metrics dashboard on your own computer, in place of AWS.
  * `lambda_function.py` and `deploy.ps1` are the AWS version. The game sends its data the same way to both.

To open the project, add the `JadeTam_TechnicalDemo_CodeScripts` folder in Unity Hub (Unity 6000.3.28f1) and open `Assets/Scenes/Main.unity`.
