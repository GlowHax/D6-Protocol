using UnityEngine;
using UnityEngine.UI;

public class Die : MonoBehaviour
{
    public DieInstance Instance { get; private set; }

    [SerializeField] private Image faceImg;
    [SerializeField] private Image goldenMarkImg;
    [SerializeField] private Image frame;
    [SerializeField] private Button selectButton;

    public void Bind(DieInstance instance, bool interactable)
    {
        Instance = instance;
        selectButton.onClick.RemoveAllListeners();

        ToggleInteractability(interactable);
        UpdateVisuals(false);
    }

    public void ToggleInteractability(bool interactable)
    {
        if(interactable)
        {
            selectButton.gameObject.SetActive(true);
            selectButton.onClick.AddListener(ToggleSelect);
        }
        else
        {
            selectButton.gameObject.SetActive(false);
        }
    }

    public void ToggleSelect()
    {
        if (Instance == null || Instance.IsLocked || Instance.CurrentFace == null) return;

        Instance.IsSelected = !Instance.IsSelected;
        UpdateVisuals(true);
        GameManager.Instance.PlayerOrder.First.Value.NotifyDiceChanged();
    }

    public void Roll()
    {
        if (Instance == null) return;

        Instance.Roll();

        if (GameManager.Instance.PlayerOrder.First.Value.TurnCounter == 3)
        {
            Instance.IsSelected = true;
            Instance.IsLocked = true;
            selectButton.onClick.RemoveAllListeners();
            selectButton.gameObject.SetActive(false);
            GameManager.Instance.PlayerOrder.First.Value.NotifyDiceChanged();
        }

        UpdateVisuals(true);
    }

    private void UpdateVisuals(bool selectionVisible)
    {
        if (Instance?.CurrentFace != null)
        {
            faceImg.sprite = Instance.CurrentFace.sprite;
            goldenMarkImg.gameObject.SetActive(Instance.CurrentFace.isGolden);
        }
        else
        {
            goldenMarkImg.gameObject.SetActive(false);
        }
        
        frame.color = (Instance != null && Instance.IsSelected && selectionVisible) ? Color.green : Color.black;
    }
}