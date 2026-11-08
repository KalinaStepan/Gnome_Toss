using UnityEngine;
using UnityEngine.UI;

public class TreeGameController : MonoBehaviour
{
    // Sračky na obrazovce
    [SerializeField] private Slider timingBar;
    [SerializeField] private Button throwButton;

    // Pohyb
    [SerializeField] private float pointerSpeed = 1f;
    [SerializeField] private float cooldown = 1f;

    private float progress;
    private float cooldownRemaining;

    // Pohyb a pauza po hodu
    private void Update()
    {
        if(cooldownRemaining > 0f)
        {
            cooldownRemaining -= Time.deltaTime;
            throwButton.interactable = cooldownRemaining <= 0f;
            return;
        }
        progress += Time.deltaTime * pointerSpeed;
        timingBar.value = Mathf.PingPong(progress, 1f);
    }

    public void TryThrow ()
    {
        if(cooldownRemaining > 0f)
        {
            return;
        }
        if(GameManager.Instance == null)
        {
            Debug.LogError("Chybí GameManager. Spusť hru přes MainMenu.");
            return;
        }
        // Lišta
        float distance = Mathf.Abs(timingBar.value - 0.5f);
        int reward;
        string grade;
        if(distance <= 0.05f)
        {
            grade = "PERFECT";
            reward = 10;
        }
        else if (distance <= 0.2f)
        {
            grade = "GOOD";
            reward = 5;
        }
        else
        {
            grade = "MISS";
            reward = 0;
        }
        reward = TossUpgrades.GetThrowReward(reward, GameManager.Instance.ThrowPowerLevel);
        if (reward > 0 && GameManager.Instance.HasCriticalUpgrade &&
            UnityEngine.Random.value < TossUpgrades.CriticalChance)
        {
            reward *= 2;
            grade += " CRITICAL";
        }
        GameManager.Instance.AddCoins(reward);
        Debug.Log($"{grade}! + {reward} mincí");
        cooldownRemaining = cooldown;
        throwButton.interactable = false;
    }

    public void BuyThrowPower()
    {
        GameManager.Instance?.BuyThrowPower();
    }

    public void BuyCritical()
    {
        GameManager.Instance?.BuyCritical();
    }
}
