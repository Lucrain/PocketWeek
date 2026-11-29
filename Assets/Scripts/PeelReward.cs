using UnityEngine;
using UnityEngine.Playables;

// The reward: a PEEL! sticker sits on top of the Streak Shield card.
// Clicking the sticker plays the Peel Timeline (the sticker rips away, the card pops,
// and a Signal shakes the screen). The Timeline turns the Next button on at the end.
public class PeelReward : MonoBehaviour
{
    [SerializeField] private PlayableDirector director;
    [SerializeField] private GameObject sticker;
    [SerializeField] private GameObject nextButton;

    private bool peeled;

    // Called by GameManager when the reward screen opens.
    public void Show()
    {
        peeled = false;
        sticker.SetActive(true);
        nextButton.SetActive(false);
        director.time = 0;
        director.Evaluate(); // put everything back at the start of the Timeline
    }

    // Called by the button on the sticker.
    public void Peel()
    {
        if (peeled)
        {
            return;
        }
        peeled = true;
        director.Play();
    }
}
