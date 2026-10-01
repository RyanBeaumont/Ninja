using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

[System.Serializable] public class ShopItem
{
    public InventoryItem item;
    public int cost;
}

public class Shop : ChainedInteractable
{
    [Tooltip("Optional stable ID for this shop. Leave empty to use the scene and position.")]
    public string shopID;
    public List<ShopItem> items;
    bool shopActive = false;
    public Image cancel;
    GameObject shopUI;
    TMP_Text descriptionText;
    GameObject container;

    protected override void Awake()
    {
        base.Awake();
        if (string.IsNullOrEmpty(shopID))
            shopID = encounterID;

        var startingStock = new List<int>();
        foreach (var item in items)
            startingStock.Add(item.item.quantity);

        var savedStock = GameManager.Instance.RegisterShop(shopID, startingStock);
        for (int i = 0; i < items.Count && i < savedStock.Count; i++)
            items[i].item.quantity = savedStock[i];
    }

    public override void Interact()
    {
        shopActive = true;
        shopUI = Instantiate(Resources.Load<GameObject>("Shop"));
        shopUI.name = "ShopUI";
        container = shopUI.transform.Find("Scroll View/Viewport/Content").gameObject;
        descriptionText = shopUI.transform.Find("Description/Text (TMP)").GetComponent<TMP_Text>();
        //unlock cursor
        AudioManager.Instance.PlaySoundEffect("ChaChing");
        Time.timeScale = 0f;
        GameManager.Instance.SetGameplayState(GameplayState.Dialog);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UpdateShop();
    }

    public void UpdateShop()
    {
        shopUI.transform.Find("Title").GetComponent<TMP_Text>().text = $"SHOP: You have ${YourParty.instance.gold}";

        //Clear container
        foreach(Transform child in container.transform){Destroy(child.gameObject);}
        int selectedIndex = 0;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            var currentSelected = EventSystem.current.currentSelectedGameObject.transform;
            while (currentSelected != null && currentSelected.parent != container.transform)
            {
                currentSelected = currentSelected.parent;
            }
            if (currentSelected != null && currentSelected.parent == container.transform)
            {
                selectedIndex = currentSelected.GetSiblingIndex();
            }
        }

        foreach(ShopItem item in items)
        {
            var realItem = GameManager.Instance.GetInventoryItemByName(item.item.itemName);
            item.item.description = realItem.description;
            if(item.item.quantity <= 0) continue;
            var itemGO = Instantiate(Resources.Load<GameObject>("InventoryItem"), container.transform);
            var itemText = itemGO.GetComponentInChildren<TMPro.TMP_Text>();
            if(itemText != null)
            {
                itemText.text = $"{item.item.itemName} - ${item.cost} ({item.item.quantity} left)";
            }
            var itemImage = itemGO.transform.Find("Image").GetComponent<UnityEngine.UI.Image>();
            if(itemImage != null)
            {
                var sprite = Resources.Load<Sprite>($"Items/{item.item.itemName}");
                if(sprite != null)
                {
                    itemImage.sprite = sprite;
                }
            }
            var itemButton = itemGO.GetComponent<UnityEngine.UI.Button>();
            itemButton.onClick.AddListener(() => {
                BuyItem(item);
            });
            //mouse enter to show description
            var hover = itemGO.AddComponent<PointerHoverHandler>();

            hover.onEnter = () =>{ShowItemDescription(item.item);};
        }

        if (container.transform.childCount > 0 && EventSystem.current != null)
        {
            StartCoroutine(RestoreShopSelection(selectedIndex));
        }
    }

    private IEnumerator RestoreShopSelection(int selectedIndex)
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();

        if (container == null || container.transform.childCount == 0 || EventSystem.current == null)
            yield break;

        selectedIndex = Mathf.Clamp(selectedIndex, 0, container.transform.childCount - 1);
        var selectedItem = container.transform.GetChild(selectedIndex).gameObject;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(selectedItem);
        var selectable = selectedItem.GetComponent<Selectable>();
        selectable?.Select();
    }

    void ShowItemDescription(InventoryItem item)
    {

      descriptionText.text = item.description;
    }

    void BuyItem(ShopItem item)
    {
        if(YourParty.instance.gold >= item.cost)
        {
            AudioManager.Instance.PlaySoundEffect("ChaChing");
            YourParty.instance.gold -= item.cost;
            GameManager.Instance.AddInventoryItem(item.item.itemName, 1);
            item.item.quantity -= 1;
            var currentStock = new List<int>();
            foreach (var shopItem in items)
                currentStock.Add(shopItem.item.quantity);
            GameManager.Instance.UpdateShopStock(shopID, currentStock);
            UpdateShop();
        }
        else
        {
            AudioManager.Instance.PlaySoundEffect("Negative");
            GameManager.Instance.ShowMessage("Too poor");
        }
    }

    void Update()
    {
        if(shopActive && Input.GetButtonDown("Cancel"))
        {
            //set cursor locked
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            shopActive = false;
            Destroy(shopUI);
            Time.timeScale = 1f;
            CallNext();
        }
    }
}


