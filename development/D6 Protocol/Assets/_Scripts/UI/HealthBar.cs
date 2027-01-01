using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public TMP_Text healthText;
    public Image healthBar;

    public float Health;
    int maxHealth = 15;

    private void Awake()
    {
        Health = maxHealth;
    }

    private void Start()
    {
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        healthText.text = $"{Health}/{maxHealth}";
        healthBar.fillAmount = Health / maxHealth;
        Color healthColor = Color.Lerp(Color.red, new Color(0, 0.7f, 0), (Health/maxHealth));
        healthBar.color = healthColor;
    }

    public void SetHealth(int currentHealth, int maxHealth)
    {
        float ratio = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
        healthText.text = $"{currentHealth}/{maxHealth}";
        healthBar.fillAmount = ratio;
        healthBar.color = Color.Lerp(Color.red, new Color(0, 0.7f, 0), ratio);
    }

    public void ChangeHealth(int difference) 
    {
        if(difference < 0 && Health + difference < 0)
        {
            Health = 0;
        }
        else if(difference > 0 && Health + difference > maxHealth)
        {
            Health = maxHealth;
        }
        else
        {
            Health += difference;
        }

        UpdateVisuals();
    }
}
