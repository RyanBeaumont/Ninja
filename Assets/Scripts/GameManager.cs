using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Cinemachine;
using System.Collections;
using Unity.VisualScripting;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UI;
using Object = UnityEngine.Object;
public enum GameplayState{FreeMovement, RestrictedMovement, Dialog, Combat}
[System.Serializable] public class InventoryItem
{
    public string itemName;
    public int quantity;
    public string description;
    public int mpCost = 2;

    public string function = "EquipItem";
    public InventoryItem(string name, int qty)
    {
        itemName = name;
        quantity = qty;
    }
    public GameAction gameAction;
    public System.Action<Menu> outOfBattleAction;
}

[System.Serializable] public class Equipment : InventoryItem
{
    public StatusEffect[] statusEffects;
    public string type;
    public Equipment(string name, int qty) : base(name, qty)
    {
        function = ""; // Equipment doesn't use functions
    }
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    
    GameplayState gameplayState;
    float freeze = 0f;
    public int currentSpawnPointIndex = 0;
    public int sceneVariant = 0;
    public int maxActiveBots = 2;
    [HideInInspector] public List<string> quests = new List<string>();
    public List<InventoryItem> inventory = new List<InventoryItem>();
    Transform battleHUD;
    GameObject ui;
    TMP_Text message;
    Material skyboxMaterial;
    GameObject[] sceneVariants;
    float messageTimer = 0f;
    GameObject cameraRig;
    RectTransform inventoryUI;
    GameObject lastSelected;
    PlayerInput playerInput;
    public string inputIconsPath = "Sprites/Icons_Keyboard";
    public event Action inputIconsChanged;
    public float playTime = 0f;
    public bool controllerMode = false;
    Menu menu;

    public List<string> finishedEncounters = new List<string>();
    private readonly Dictionary<string, List<int>> shopStock = new Dictionary<string, List<int>>();



    public InventoryItem GetInventoryItemByName(string name){
        InventoryItem newItem = new InventoryItem(name,1);
        var battleManager = FindFirstObjectByType<BattleManager>();
        
        switch(name){
            case "Coke":
                newItem = new InventoryItem(name,1);
                newItem.description = "Good for your HEALTH... You think. Can be used in combat";
                newItem.outOfBattleAction = (menu) => {
                    var pm = YourParty.instance.GetPartyMember(menu.currentCharacter);
                    if(pm != null)
                    {
                        var multiplier = 10f; 
                        if(pm.subClass == CardClass.Grappler) multiplier = 20f; 
                        if(pm.mainClass == CardClass.Grappler) multiplier = 30f;
                        var maxHp = pm.level * multiplier + 50f;
                        float healAmount = 50f;
                        pm.hpPercentage += healAmount / maxHp;
                        if(pm.hpPercentage > 1f) pm.hpPercentage = 1f;
                    }
                };
                newItem.gameAction = new HealAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                    healAmount = "50"
                };
            break;
            case "Water":
                newItem = new InventoryItem(name,1);
                newItem.description = "Purge all debuffs and heal slightly";
                newItem.gameAction = new PurgeDebuffsAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                };
                break;
            case "Ramen":
                newItem = new InventoryItem(name,1);
                newItem.description = "Restores Full HP";
                newItem.mpCost = 3;
                newItem.outOfBattleAction = (menu) => {
                    var pm = YourParty.instance.GetPartyMember(menu.currentCharacter);
                    if(pm != null)
                    {
                        pm.hpPercentage = 1f;
                    }
                };
                newItem.gameAction = new HealAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                    healAmount = "500"
                };
            break;
            case "Bang":
                newItem = new InventoryItem(name,1);
                newItem.description = "Throw at an enemy to deal psychic damage.";
                newItem.mpCost = 0;
                newItem.gameAction = new DamageAction()
                {
                    targetType = TargetType.SingleEnemy,
                    animation = "Throw",
                    damageType = DamageType.Psychic,
                    damage = "25",
                    hits = 1,
                    bonusActions = 1
                };
            break;
            case "Lockpick":
                newItem = new InventoryItem(name,1);
                newItem.description = "You made this out of a hairpin! Perks of having long, luscious locks";
            break;
            case "Coffee":
                newItem = new InventoryItem(name,1);
                newItem.mpCost = 0;
                newItem.description = "Gives you the jitters, the craps, and 3 MP. You drink it BLACK, because you are A REAL MAN";
                newItem.gameAction = new GainMPAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                    mpAmount = "3",
                };
            break;
            case "Beer":
                newItem = new InventoryItem(name,1);
                newItem.description = "It make you crunk";
                newItem.gameAction = new StatusEffectAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                    statusEffect = CardDatabase.Instance.getStatusEffect("Drunk")
                };
            break;
            case "DrPepper":
                newItem = new InventoryItem(name,1);
                newItem.mpCost = 3;
                newItem.description = "The Dr is In! Instantly revives an ally and restores 50% HP";
                newItem.gameAction = new ReviveAction()
                {
                    targetType = TargetType.SingleAlly,
                    animation = "Drink",
                };
                newItem.outOfBattleAction = (menu) => {
                    var pm = YourParty.instance.GetPartyMember(menu.currentCharacter);
                    if(pm != null && pm.alive == false)
                    {
                        pm.alive = true;
                        pm.hpPercentage = 0.5f;
                    }
                    else
                    {
                        ShowMessage("This item can only be used if you're dead!");
                    }
                };
            break;
            case "Coca-Cola Keg":
                newItem = new InventoryItem(name,1);
                newItem.mpCost = 3;
                newItem.description = "Now with 3000 calories! Enough health for the whole party to drink at once!";
                newItem.outOfBattleAction = (menu) => {
                    foreach(PartyMember pm in YourParty.instance.reserve)
                    {
                        var multiplier = 10f; 
                        if(pm.subClass == CardClass.Grappler) multiplier = 20f; 
                        if(pm.mainClass == CardClass.Grappler) multiplier = 30f;
                        var maxHp = pm.level * multiplier + 50f;
                        float healAmount = 50f;
                        pm.hpPercentage += healAmount / maxHp;
                        if(pm.hpPercentage > 1f) pm.hpPercentage = 1f;
                    }
                };
                newItem.gameAction = new HealAction()
                {
                    targetType = TargetType.AllAllies,
                    animation = "Drink",
                    healAmount = "50",
                    text = "Party: Started. Bass: Bumpin'. Health: Restored"
                };
            break;
            case "Leather Vest":
                newItem = new Equipment(name,1)
                {
                    description = "+30 Max HP",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Armored",
                            stat = "MAXHP",
                            amount = 30,
                            duration = -1
                        },
                    },
                    type = "Body"
                };
            break;
            case "Jockstrap":
                newItem = new Equipment(name,1)
                {
                    description = "Protection for the Crown Jewels, +50 Max HP",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Jockstrap",
                            stat = "MAXHP",
                            amount = 50,
                            duration = -1
                        }
                    },
                    type = "Drip"
                };
            break;
            case "Viking Helmet":
                newItem = new Equipment(name,1)
                {
                    description = "+5 Attack",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "VikingHelmet",
                            stat = "ATK",
                            amount = 5,
                            duration = -1
                        }
                    },
                    type = "Head"
                };
            break;
            case "Brass Knuckles":
                newItem = new Equipment(name,1)
                {
                    description = "+5 Attack",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "BrassKnuckles",
                            stat = "ATK",
                            amount = 5,
                            duration = -1
                        }
                    },
                    type = "Drip"
                };
            break;
            case "Bicycle Helmet":
                newItem = new Equipment(name,1)
                {
                    description = "+20 Max HP",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Helmet",
                            stat = "MAXHP",
                            amount = 20,
                            duration = -1
                        },
                    },
                    type = "Head"
                };
            break;
            case "Mind Helmet":
                newItem = new Equipment(name,1)
                {
                    description = "Protects against tinfoil swords. +3 PSY",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Mind Helmet",
                            stat = "PSY",
                            amount = 3,
                            duration = -1
                        }
                    },
                    type = "Head"
                };
            break;
            case "Ninja Headband":
                newItem = new Equipment(name,1)
                {
                    description = "+5 Speed (but only if you run with your hands behind you)",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Headband",
                            stat = "SPD",
                            amount = 5,
                            duration = -1
                        }
                    },
                    type = "Head"
                };
            break;
            case "Dark Black Clothes":
                newItem = new Equipment(name,1)
                {
                    description = "Your first 3 turns apply Poison",
                    statusEffects = new StatusEffect[]
                    {
                        CardDatabase.Instance.getStatusEffect("Poisoner",1,3)
                    },
                    type = "Body"
                };
            break;
            case "Shirt of Ab Visibility":
                newItem = new Equipment(name,1)
                {
                    description = "+15 Attack. +25% Damage Taken",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Shirt of Ab Visibility",
                            stat = "ATK",
                            amount = 15,
                            duration = -1
                        },
                        new StatusEffect()
                        {
                            name = "Shirt of Ab Visibility",
                            stat = "DEF",
                            amount = .25f,
                            duration = -1
                        }
                    },
                    type = "Body"
                };
            break;
            case "Suit of Armor":
                newItem = new Equipment(name,1)
                {
                    description = "Increases your Health by 50%",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Armor",
                            stat = "MAXHP",
                            amount = 1.5f,
                            additive = false,
                            duration = -1
                        }
                    },
                    type = "Body"
                };
            break;
            case "Keg Backpack":
                newItem = new Equipment(name,1)
                {
                    description = "Provides a steady stream of coke for you to drink each turn",
                    statusEffects = new StatusEffect[]
                    {
                        CardDatabase.Instance.getStatusEffect("Keg Backpack")
                    },
                    type = "Drip"
                };
            break;
            case "Hair Mace":
                newItem = new Equipment(name,1)
                {
                    description = "The only weapon a dojo girl needs. +5 ATK and +3 PSY",
                    statusEffects = new StatusEffect[]
                    {
                        new StatusEffect()
                        {
                            name = "Hair Mace",
                            stat = "ATK",
                            amount = 5,
                            duration = -1
                        },
                        new StatusEffect()
                        {
                            name = "Hair Mace",
                            stat = "PSY",
                            amount = 3,
                            duration = -1
                        }
                    },
                    type = "Drip"
                };
            break;
            case "Rocket Fist":
                newItem = new Equipment(name,1)
                {
                    description = "Increase your Attack by 10 with every kill",
                    statusEffects = new StatusEffect[]
                    {
                        CardDatabase.Instance.getStatusEffect("Rocket Fist")
                    },
                    type = "Drip"
                };
            break;
            
        }
        return newItem;
    }

    public void SetGameplayState(GameplayState newState)
    { 
        gameplayState = newState; 
        if(battleHUD != null)
        {
            if(gameplayState == GameplayState.Combat)
            {
                battleHUD.gameObject.SetActive(true);
            }
            else
            {
                battleHUD.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        playerInput.onControlsChanged += OnControlsChanged;
    }

    private void OnDisable()
    {
        playerInput.onControlsChanged -= OnControlsChanged;
    }

    private void OnControlsChanged(PlayerInput input)
    {
        controllerMode = input.currentControlScheme == "Gamepad";
        //Detect xbox vs playstation
        if(controllerMode)
        {
            var gamepad = Gamepad.current;
            if(gamepad != null)
            {
                if(gamepad is XInputController)
                {
                    Debug.Log("Xbox controller detected");
                    inputIconsPath = "Sprites/Icons_Xbox";
                }
                else
                {
                    Debug.Log("Other controller detected");
                    inputIconsPath = "Sprites/Icons_PS";
                }
            }
        }
        if(controllerMode)
        {
            Debug.Log("Controller detected");
            StartCoroutine(SelectDefault());
        }
        else
        {
            Debug.Log("Keyboard/Mouse detected");
            inputIconsPath = "Sprites/Icons_Keyboard";
        }

        inputIconsChanged?.Invoke();
    }


    public IEnumerator SelectDefault()
    {
        if(controllerMode == false) yield break;
        yield return new WaitForEndOfFrame();
        if(EventSystem.current == null) yield break;

        // First check for buttons tagged "DefaultButton" and visible + interactable
        var defaultSelectable = GameObject.FindGameObjectsWithTag("DefaultButton")
            .Select(go => go.GetComponent<Selectable>())
            .FirstOrDefault(s => s != null && s.IsActive() && s.interactable);
        if(defaultSelectable != null)
        {
            EventSystem.current.SetSelectedGameObject(defaultSelectable.gameObject);
            defaultSelectable.Select();
            yield break;
        }

        // Fallback: first selectable that is visible and interactable
        var firstSelectable = FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(s => s != null && s.IsActive() && s.interactable);
        if(firstSelectable != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelectable.gameObject);
            firstSelectable.Select();
        }
    }

    public void Freeze(float t){freeze = t;}
    public bool IsFrozen(){return (freeze > 0f);}

    public GameplayState GetGameplayState(){return gameplayState;}

    /// <summary>
    /// Cleanly resets the game by destroying all persistent singletons and loading the TitleScene.
    /// Call this from anywhere to reset the game state.
    /// </summary>
    public static void Reset()
    {
        Time.timeScale = 1f;
        
        // Clean up GameManager
        if (Instance != null)
        {
            Object.Destroy(Instance.gameObject);
            Instance = null;
        }
        
        // Clean up YourParty
        if (YourParty.instance != null)
        {
            Object.Destroy(YourParty.instance.gameObject);
            YourParty.instance = null;
        }
        
        // Load TitleScene
        SceneManager.LoadScene("TitleScene");
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        playerInput = GetComponent<PlayerInput>();

        // Set the singleton reference
        Instance = this;
        DontDestroyOnLoad(this.gameObject);
        Object.Instantiate(Resources.Load<GameObject>("AudioManager"));
    }


    void Start()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        //message = GameObject.Find("MainCanvas/OtherHUD/Message").GetComponent<TMP_Text>();
         sceneVariants = GameObject.FindGameObjectsWithTag("SceneVariant");
        ChangeSceneVariant();
        if(EventSystem.current == null)
            Object.Instantiate(Resources.Load<GameObject>("EventSystem"));
        menu = FindFirstObjectByType<Menu>();
   
    }

    public GameObject GetCamera(out Animator cameraAnimator, out CinemachineCamera cutsceneCamera)
    {
        if(cameraRig == null)
        {
            cameraRig = Instantiate(Resources.Load<GameObject>("CameraRig"));
        }

        cameraAnimator = cameraRig.GetComponent<Animator>();
        cutsceneCamera = cameraRig.GetComponentInChildren<CinemachineCamera>();
        // Give the cutscene camera a high priority so it wins over gameplay vcams while active
        cutsceneCamera.Priority = 10;
        cameraRig.transform.SetParent(null);
        cameraRig.transform.localPosition = Vector3.zero;
        cameraRig.transform.localRotation = Quaternion.identity;
        var bg = cameraRig.transform.Find("CameraPosition/CutsceneCamera/Background").GetComponent<SpriteRenderer>();
        bg.enabled = false;
        return cameraRig;
    }

    public void DestroyCamera()
    {
        print("Destorying camera");
        if (cameraRig == null) return;

        var cutsceneCamera = cameraRig.GetComponentInChildren<CinemachineCamera>();
        if (cutsceneCamera != null)
            cutsceneCamera.Priority = 0;

        cameraRig.transform.SetParent(null);
        cameraRig.transform.localScale = Vector3.one;
        cameraRig.transform.localPosition = Vector3.zero;
        cameraRig.transform.localRotation = Quaternion.identity;
        //set main camera culling mask to "everything"
        //Camera.main.cullingMask = -1;
        var bg = cameraRig.transform.Find("CameraPosition/CutsceneCamera/Background").GetComponent<SpriteRenderer>();
        bg.enabled = false;
    }


    public IEnumerator Fade(bool toBlack, Transform cameraTarget = null)
    {
        if(toBlack)
        {
        var player = GameObject.FindGameObjectWithTag("Player").transform;
        //player.GetComponentInChildren<Animator>().Play("ArmsCrossed");
        }
        var ui = GameObject.Find("MainCanvas");
        var imgToFade = ui.transform.Find("OtherHUD/Black").GetComponent<UnityEngine.UI.Image>();
        if(cameraTarget != null)
        {
            var cam = GetCamera(out var cameraAnimator, out var cutsceneCamera);
            cam.transform.position = cameraTarget.position;
            // Ensure this cutscene camera has highest priority during the fade
            cutsceneCamera.Priority = 100;
            cameraAnimator.Play("Camera_Behind");
        }
        //Fade over the course of 1s
        float duration = 1f;
        float elapsed = 0f;     
        Color startColor = imgToFade.color;
        if(!toBlack){startColor = new Color(0,0,0,1); imgToFade.color = startColor;}
        Color targetColor = toBlack ? Color.black : new Color(0,0,0,0);
        while(elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if(imgToFade == null) yield break;
            imgToFade.color = Color.Lerp(startColor, targetColor, elapsed / duration);
            yield return null;
        }
        yield return new WaitForSeconds(0.1f);
        
    }

    void Update()
    {

        //Debug selected
        var current = EventSystem.current.currentSelectedGameObject;

        if (current != lastSelected)
        {
            Debug.Log("Selected: " +
                (current ? current.name : "NULL"));

            lastSelected = current;
        }

        if(messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if(messageTimer <= 0f)
            {
                message.text = "";
            }
        }

        playTime += Time.unscaledDeltaTime;

    }

    public void ShowMessage(string msg)
    {
        if(message == null || msg == "") return;
        var messageInstance = Instantiate(Resources.Load<GameObject>("MessagePopup"), message.transform);
        messageInstance.GetComponent<PopupMessage>().SetMessage(msg, Color.white);
    }

    public void StartSceneTransition(string sceneName, int spawnPointIndex, int sceneVariant, Transform cameraTarget = null, Material skyboxMaterial = null)
    {
        StartCoroutine(SceneTransition(sceneName, spawnPointIndex, sceneVariant, cameraTarget, skyboxMaterial));
    }

    public IEnumerator SceneTransition(string sceneName, int spawnPointIndex, int newSceneVariant, Transform cameraTarget, Material skyboxMaterial)
    {
        yield return StartCoroutine(Fade(true, cameraTarget));
        ChangeScene(sceneName, spawnPointIndex, newSceneVariant, skyboxMaterial);
        yield return new WaitForSeconds(0.1f);
        Debug.Log("SceneTransition complete");
        yield return StartCoroutine(Fade(false, cameraTarget));
    }

    public void SetSpawnPoint(int spawnPointIndex)
    {
        currentSpawnPointIndex = spawnPointIndex;
    }

    public void ChangeScene(string sceneName, int spawnPointIndex, int newSceneVariant, Material sbMaterial = null)
    {
        var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        currentSpawnPointIndex = spawnPointIndex;
        sceneVariant = newSceneVariant;
        skyboxMaterial = sbMaterial;
        if(sceneName != "")
        {
            Debug.Log($"Changing scene to {sceneName} at spawn point {spawnPointIndex}");
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if(scene.name == "TitleScene"){
            Time.timeScale = 1f;
            // Unregister the callback before destroying to prevent it from firing again
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            Destroy(gameObject);
            if(YourParty.instance != null)
            {
                Destroy(YourParty.instance.gameObject);
            }
            return;
        }
        
        // Safety check to ensure this GameManager instance is still valid
        if(Instance != this)
        {
            return;
        }
        
        DisableFinishedEncounters();
        DestroyCamera();
        Time.timeScale = 1f;
        
        sceneVariants = GameObject.FindGameObjectsWithTag("SceneVariant");
        ChangeSceneVariant();
        
        SpawnPlayer(currentSpawnPointIndex);

        Invoke("TriggerSceneLoadInteractables",0.5f);
    }

    void TriggerSceneLoadInteractables(){
        foreach(SceneLoadInteractable s in FindObjectsByType<SceneLoadInteractable>(FindObjectsSortMode.None)){
            s.Interact();
            Debug.Log("Interacting with scene load");
        }
    }

    void ChangeSceneVariant()
    {
        foreach (var sv in sceneVariants)
        {
            sv.SetActive(sv.name.EndsWith($"_{sceneVariant}"));
        }
    }

    public void AddEncounter(string encounterID)
    {
        if (!finishedEncounters.Contains(encounterID))
        {
            finishedEncounters.Add(encounterID);
        }
    }

    public List<int> RegisterShop(string shopID, List<int> startingStock)
    {
        if (!shopStock.TryGetValue(shopID, out var stock))
        {
            stock = new List<int>(startingStock);
            shopStock.Add(shopID, stock);
        }

        return new List<int>(stock);
    }

    public void UpdateShopStock(string shopID, List<int> stock)
    {
        shopStock[shopID] = new List<int>(stock);
    }

    public List<SaveShopStock> GetShopStockForSave()
    {
        var savedStock = new List<SaveShopStock>();
        foreach (var shop in shopStock)
        {
            savedStock.Add(new SaveShopStock
            {
                shopID = shop.Key,
                quantities = new List<int>(shop.Value)
            });
        }

        return savedStock;
    }

    public void LoadShopStock(List<SaveShopStock> savedStock)
    {
        shopStock.Clear();
        if (savedStock == null)
            return;

        foreach (var shop in savedStock)
        {
            if (!string.IsNullOrEmpty(shop.shopID))
                shopStock[shop.shopID] = new List<int>(shop.quantities ?? new List<int>());
        }
    }

    public void DisableFinishedEncounters()
    {
        var DisableEncounterObjects = FindObjectsByType<DisableEncounter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var po in DisableEncounterObjects)
        {
            po.enabled = true; //reset
            string poID = po.encounterID;
            if (finishedEncounters.Contains(poID))
            {
                po.Interact();
            }
        }
        foreach(ConditionalEncounter c in FindObjectsByType<ConditionalEncounter>(FindObjectsSortMode.None))
        {
            c.TryCheckConditions();
        }
        
    }

    public void SpawnPlayer(int spawnPointIndex)
    {
        var player = Object.Instantiate(Resources.Load<GameObject>("Player"));
        var cam = Object.Instantiate(Resources.Load<GameObject>("MainCamera"));
        CustomPlayerInput customPlayerInput = player.GetComponent<CustomPlayerInput>();
        customPlayerInput.cameraTransform = cam.transform;
        customPlayerInput.enabled = true;
        var thirdPersonCam = Object.Instantiate(Resources.Load<GameObject>("ThirdPersonCamera"));
        var vcam = thirdPersonCam.GetComponent<CinemachineCamera>();
        //vcam.enabled = false;
        vcam.Follow = player.transform;
        vcam.LookAt = player.transform;
        vcam.enabled = true;
        //check if no event system
        if(FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            Object.Instantiate(Resources.Load<GameObject>("EventSystem"));
        }
        ui = Object.Instantiate(Resources.Load<GameObject>("MainCanvas"));
        ui.name = "MainCanvas";
        message = ui.transform.Find("OtherHUD/MessageOrigin").GetComponent<TMP_Text>();
        inventoryUI = ui.transform.Find("QuestHUD").GetComponent<RectTransform>();
        inventoryUI.gameObject.SetActive(false);
        UpdateQuests();
        var dialog = Object.Instantiate(Resources.Load<GameObject>("Dialog"));
        var spawnPoints = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Debug.Log("Found spawn points: " + spawnPoints.Length);
        //Skybox
        var skybox = Camera.main.GetComponent<Skybox>();
        if(skyboxMaterial != null){skybox.material = skyboxMaterial; skyboxMaterial = null;}
        else{ skybox.enabled = false;}
        foreach (var sp in spawnPoints)
        {
            if (sp.index == spawnPointIndex)
            {
                    player.GetComponent<CharacterController>().enabled = false;
                    player.transform.position = sp.transform.position;
                    player.transform.rotation = sp.transform.rotation;
                    player.GetComponent<CharacterController>().enabled = true;
            }
        }
        YourParty.instance.UpdateLeader();
    }

    public void AddInventoryItem(string itemName, int quantity)
    {
        ShowMessage($"Found: {itemName}");
        foreach(var item in inventory)
        {
            if(item.itemName == itemName)
            {
                item.quantity += quantity;
                return;
            }
        }
        inventory.Add(GameManager.Instance.GetInventoryItemByName(itemName));
    }
    public bool ConsumeInventoryItem(string itemName, bool consume, int quantity)
    {
        if(itemName == "") return true;
        foreach(var item in inventory)
        {
            if(item.itemName == itemName && item.quantity >= quantity)
            {
                if(consume){
                    item.quantity -= quantity;
                    if(item.quantity <= 0) inventory.Remove(item);
                    ShowMessage($"Consumed: {itemName}");
                }
                return true;

            }
        }
        return false; //fail to find
    }
    

    public void AddQuest(string questName)
    {
        if(!quests.Contains(questName))
        {
            quests.Add(questName);
            ShowMessage($"New Quest: {questName} [Press ESCAPE to view]");
            UpdateQuests();
        }
    }

    public bool ConsumeQuest(string questName, bool consume)
    {
        if(quests.Contains(questName))
        {
            
            if(consume){ShowMessage($"Quest Complete: {questName}"); quests.Remove(questName);}
            UpdateQuests();
            return true;
        }
        return false;
    }

    public void ClearQuests()
    {
        quests.Clear();
        ShowMessage("All Quests Completed");
        UpdateQuests();
    }

    void UpdateQuests()
    {
        if(inventoryUI == null) return;
        var questUI = inventoryUI.Find("CharacterContainer/Quests").GetComponent<TMP_Text>();
        
        questUI.text = "";
        foreach(var quest in quests)
        {
            questUI.text += "- " + quest + "\n";
        }
        
    }

}