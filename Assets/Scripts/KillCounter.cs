using TMPro;
using UnityEngine;

public class KillCounter : MonoBehaviour
{
    public static KillCounter instance;
    public TMP_Text label;
    public int kills;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        UpdateText();
    }

    public void AddKill()
    {
        kills++;
        UpdateText();
    }

    void UpdateText()
    {
        label.text = "Kills: " + kills;
    }
}
