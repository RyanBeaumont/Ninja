using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public string sceneName;
    public int sceneVariant;
    public int spawnPoint;
    public string locationName;
    public float playTime;
    public float gold;
    public int day;
    public List<string> playersInParty;
    public List<SavePartyMember> reserve;
    public List<string> earnedClasslessCards = new List<string>();
    public List<string> items = new List<string>();
    public List<int> itemQuantities = new List<int>();
    public List<string> finishedEncounters = new List<string>();
    public List<string> quests = new List<string>();
    public List<SaveShopStock> shopStock = new List<SaveShopStock>();

    public string saveFileName = "savefile_1";

}

public static class SaveDataBuilder
{
    public static SaveData Build(string saveFileName)
    {
        SaveData data = new SaveData();
        data.playersInParty = YourParty.instance.partyMembers;
        data.earnedClasslessCards = new List<string>(YourParty.instance.earnedClasslessCards);
        data.reserve = new List<SavePartyMember>();
        foreach (var member in YourParty.instance.reserve)
        {
            SavePartyMember saveMember = YourParty.instance.ConvertToSavePartyMember(member);
            data.reserve.Add(saveMember);
        }
        foreach(InventoryItem item in GameManager.Instance.inventory)
        {
            data.items.Add(item.itemName);
            data.itemQuantities.Add(item.quantity);
        }
        data.finishedEncounters = GameManager.Instance.finishedEncounters;
        data.quests = GameManager.Instance.quests;
        data.shopStock = GameManager.Instance.GetShopStockForSave();
        data.playTime = GameManager.Instance.playTime;
        data.gold = YourParty.instance.gold;
        data.day = YourParty.instance.day;
        data.sceneVariant = GameManager.Instance.sceneVariant;
        data.spawnPoint = GameManager.Instance.currentSpawnPointIndex;
        data.sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if(GameObject.FindFirstObjectByType<StartMusic>() != null)
        {
            data.locationName = GameObject.FindFirstObjectByType<StartMusic>().locationName;
        }
        else
        {
            data.locationName = "Unknown Location";
        }

        data.saveFileName = saveFileName;
        Debug.Log($"Saved {data.reserve.Count} reserve members to {data.saveFileName}.");

        return data;
    }
}

[System.Serializable]
public class SaveShopStock
{
    public string shopID;
    public List<int> quantities = new List<int>();
}

[System.Serializable]
public class SavePartyMember
{
    public string memberName;
    public int level;
    public int xp;
    public float hpPercentage = 1f;
    public List<string> deck;
    public List<string> equipment = new List<string>();
    public bool alive;
}

