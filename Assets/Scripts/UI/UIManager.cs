using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;
using NaitikAndNitish.World;
using NaitikAndNitish.Jobs;
using NaitikAndNitish.Heist;

namespace NaitikAndNitish.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        
        [Header("Canvas References")]
        [SerializeField] private Canvas mainCanvas;
        [SerializeField] private CanvasGroup hudGroup;
        [SerializeField] private CanvasGroup menuGroup;
        
        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI fineText;
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private TextMeshProUGUI dayText;
        [SerializeField] private TextMeshProUGUI locationText;
        [SerializeField] private Image healthBar;
        [SerializeField] private Image staminaBar;
        [SerializeField] private Image wantedBar;
        [SerializeField] private TextMeshProUGUI characterNameText;
        [SerializeField] private Image characterPortrait;
        
        [Header("Minigame Panels")]
        [SerializeField] private GameObject mopMinigamePanel;
        [SerializeField] private GameObject dustMinigamePanel;
        [SerializeField] private GameObject trashMinigamePanel;
        [SerializeField] private GameObject organizeMinigamePanel;
        [SerializeField] private GameObject pickpocketMinigamePanel;
        [SerializeField] private GameObject lockpickMinigamePanel;
        [SerializeField] private GameObject wireCutMinigamePanel;
        [SerializeField] private GameObject vaultHackMinigamePanel;
        [SerializeField] private GameObject cookingRhythmPanel;
        [SerializeField] private GameObject teachingMinigamePanel;
        [SerializeField] private GameObject sortingMinigamePanel;
        [SerializeField] private GameObject laundryMinigamePanel;
        [SerializeField] private GameObject dialogueMinigamePanel;
        [SerializeField] private GameObject questionPanel;
        [SerializeField] private GameObject filingTaskPanel;
        
        [Header("Menus")]
        [SerializeField] private GameObject sleepMenu;
        [SerializeField] private GameObject sofaMenu;
        [SerializeField] private GameObject tvChannelMenu;
        [SerializeField] private GameObject kitchenMenu;
        [SerializeField] private GameObject jobBoardMenu;
        [SerializeField] private GameObject shopMenu;
        [SerializeField] private GameObject atmMenu;
        [SerializeField] private GameObject inventoryMenu;
        [SerializeField] private GameObject characterMenu;
        [SerializeField] private GameObject mapMenu;
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject heistPlannerMenu;
        [SerializeField] private GameObject heistHUD;
        
        [Header("Notifications")]
        [SerializeField] private GameObject notificationPrefab;
        [SerializeField] private Transform notificationContainer;
        [SerializeField] private float notificationDuration = 3f;
        
        [Header("Cutscene")]
        [SerializeField] private GameObject cutscenePanel;
        [SerializeField] private TextMeshProUGUI cutsceneText;
        [SerializeField] private Image cutsceneBackground;
        
        // Minigame callbacks
        private System.Action<bool, int> currentMinigameCallback;
        private System.Action<bool> currentBoolCallback;
        private System.Action<int> currentIntCallback;
        private System.Action<KitchenInteractable.Recipe> currentRecipeCallback;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Hide all panels initially
            HideAllPanels();
            
            // Subscribe to events
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTimeChanged += UpdateTimeDisplay;
                GameManager.Instance.OnFineFundChanged += UpdateFineDisplay;
                GameManager.Instance.OnCashChanged += UpdateMoneyDisplay;
                GameManager.Instance.OnBankBalanceChanged += UpdateBankDisplay;
                GameManager.Instance.OnCharacterSwitched += UpdateCharacterDisplay;
                GameManager.Instance.OnGameStateChanged += OnGameStateChanged;
            }
        }
        
        private void Start()
        {
            UpdateAllDisplays();
        }
        
        private void OnGameStateChanged(GameState state)
        {
            bool showHUD = state == GameState.FreeRoam || state == GameState.Job || state == GameState.Prison || state == GameState.HeistActive;
            hudGroup.alpha = showHUD ? 1f : 0f;
            hudGroup.interactable = showHUD;
            hudGroup.blocksRaycasts = showHUD;
        }
        
        private void UpdateAllDisplays()
        {
            UpdateTimeDisplay(GameManager.Instance?.WorldTime);
            UpdateFineDisplay(GameManager.Instance?.FineFund ?? 0);
            UpdateMoneyDisplay(GameManager.Instance?.NCash ?? 0, GameManager.Instance?.N2Cash ?? 0);
            UpdateBankDisplay(GameManager.Instance?.BankBalance ?? 0);
            UpdateCharacterDisplay(GameManager.Instance?.ActiveCharacter ?? CharacterType.Naitik);
        }
        
        private void UpdateTimeDisplay(WorldTime time)
        {
            if (timeText != null) timeText.text = time.GetTimeString();
            if (dayText != null) dayText.text = $"Day {time.day} - {time.GetDayName()}";
        }
        
        private void UpdateFineDisplay(int fine)
        {
            if (fineText != null) fineText.text = $"Fine: ₹{fine}/₹{GameManager.Instance?.FineTarget ?? 50000}";
        }
        
        private void UpdateMoneyDisplay(int naitik, int nitish)
        {
            if (moneyText != null)
            {
                CharacterType active = GameManager.Instance?.ActiveCharacter ?? CharacterType.Naitik;
                int cash = active == CharacterType.Naitik ? naitik : nitish;
                moneyText.text = $"₹{cash}";
            }
        }
        
        private void UpdateBankDisplay(int balance)
        {
            // Bank balance shown in ATM menu
        }
        
        private void UpdateCharacterDisplay(CharacterType character)
        {
            if (characterNameText != null)
                characterNameText.text = character == CharacterType.Naitik ? "Naitik" : "Nitish";
            
            // Update portrait
        }
        
        // ============ NOTIFICATIONS ============
        public void ShowNotification(string message, float duration = -1f)
        {
            if (notificationPrefab == null || notificationContainer == null) return;
            
            var notif = Instantiate(notificationPrefab, notificationContainer);
            var text = notif.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.text = message;
            
            float dur = duration > 0 ? duration : notificationDuration;
            StartCoroutine(DestroyNotification(notif, dur));
        }
        
        private IEnumerator DestroyNotification(GameObject notif, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (notif != null) Destroy(notif);
        }
        
        // ============ INTERACTION MENUS ============
        public void ShowSleepMenu(int hours = 8, int heal = 100, int stamina = 100, System.Action onSleep = null, System.Action onRest = null)
        {
            if (sleepMenu == null) return;
            
            sleepMenu.SetActive(true);
            
            var sleepBtn = sleepMenu.transform.Find("SleepButton")?.GetComponent<Button>();
            var restBtn = sleepMenu.transform.Find("RestButton")?.GetComponent<Button>();
            var cancelBtn = sleepMenu.transform.Find("CancelButton")?.GetComponent<Button>();
            var infoText = sleepMenu.transform.Find("InfoText")?.GetComponent<TextMeshProUGUI>();
            
            if (infoText != null)
                infoText.text = $"Sleep {hours} hours\nRestore {heal} Health, {stamina} Stamina";
            
            if (sleepBtn != null)
            {
                sleepBtn.onClick.RemoveAllListeners();
                sleepBtn.onClick.AddListener(() => { HideAllPanels(); onSleep?.Invoke(); });
            }
            
            if (restBtn != null)
            {
                restBtn.onClick.RemoveAllListeners();
                restBtn.onClick.AddListener(() => { HideAllPanels(); onRest?.Invoke(); });
            }
            
            if (cancelBtn != null)
                cancelBtn.onClick.AddListener(HideAllPanels);
        }
        
        public void ShowSofaMenu(System.Action onSit, System.Action onWatchTV, System.Action onStand)
        {
            if (sofaMenu == null) return;
            
            sofaMenu.SetActive(true);
            
            var sitBtn = sofaMenu.transform.Find("SitButton")?.GetComponent<Button>();
            var tvBtn = sofaMenu.transform.Find("TVButton")?.GetComponent<Button>();
            var standBtn = sofaMenu.transform.Find("StandButton")?.GetComponent<Button>();
            
            if (sitBtn != null) sitBtn.onClick.AddListener(() => { HideAllPanels(); onSit?.Invoke(); });
            if (tvBtn != null) tvBtn.onClick.AddListener(() => { HideAllPanels(); onWatchTV?.Invoke(); });
            if (standBtn != null) standBtn.onClick.AddListener(() => { HideAllPanels(); onStand?.Invoke(); });
        }
        
        public void ShowTVChannels()
        {
            if (tvChannelMenu == null) return;
            tvChannelMenu.SetActive(true);
            
            // Populate with TVInteractable channels
        }
        
        public void ShowTVChannelMenu(List<TVInteractable.TVChannel> channels, int currentIndex, System.Action<int> onChange, System.Action onClose)
        {
            if (tvChannelMenu == null) return;
            tvChannelMenu.SetActive(true);
            
            var container = tvChannelMenu.transform.Find("ChannelList");
            var template = container?.Find("ChannelTemplate")?.gameObject;
            
            if (container != null && template != null)
            {
                // Clear existing
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                for (int i = 0; i < channels.Count; i++)
                {
                    var item = Instantiate(template, container);
                    item.SetActive(true);
                    
                    var nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var descText = item.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
                    var selectBtn = item.transform.Find("SelectButton")?.GetComponent<Button>();
                    
                    if (nameText != null) nameText.text = channels[i].name;
                    if (descText != null) descText.text = channels[i].description;
                    if (selectBtn != null)
                    {
                        int index = i;
                        selectBtn.onClick.AddListener(() => { onChange?.Invoke(index); });
                        selectBtn.interactable = i != currentIndex;
                    }
                }
            }
            
            var closeBtn = tvChannelMenu.transform.Find("CloseButton")?.GetComponent<Button>();
            if (closeBtn != null) closeBtn.onClick.AddListener(() => { HideAllPanels(); onClose?.Invoke(); });
        }
        
        public void ShowKitchenMenu(List<KitchenInteractable.Recipe> recipes, NaitikAndNitish.Player.CharacterController player, System.Action<KitchenInteractable.Recipe> onCook, System.Action<KitchenInteractable.Recipe> onEat)
        {
            if (kitchenMenu == null) return;
            kitchenMenu.SetActive(true);
            
            var container = kitchenMenu.transform.Find("RecipeList");
            var template = container?.Find("RecipeTemplate")?.gameObject;
            
            if (container != null && template != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                foreach (var recipe in recipes)
                {
                    var item = Instantiate(template, container);
                    item.SetActive(true);
                    
                    var nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var descText = item.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
                    var cookBtn = item.transform.Find("CookButton")?.GetComponent<Button>();
                    var eatBtn = item.transform.Find("EatButton")?.GetComponent<Button>();
                    var ingredientsText = item.transform.Find("IngredientsText")?.GetComponent<TextMeshProUGUI>();
                    
                    if (nameText != null) nameText.text = recipe.name;
                    if (descText != null) descText.text = $"+{recipe.healthRestore} HP, +{recipe.staminaRestore} Stamina";
                    if (ingredientsText != null) ingredientsText.text = "Ingredients: " + string.Join(", ", recipe.ingredients);
                    
                    bool hasIngredients = true;
                    foreach (var ing in recipe.ingredients)
                    {
                        if (!player.HasItem(ing)) { hasIngredients = false; break; }
                    }
                    
                    if (cookBtn != null)
                    {
                        cookBtn.onClick.AddListener(() => { HideAllPanels(); onCook?.Invoke(recipe); });
                        cookBtn.interactable = hasIngredients;
                    }
                    
                    string foodID = $"cooked_{recipe.name.ToLower().Replace(" ", "_")}";
                    bool hasFood = player.HasItem(foodID);
                    if (eatBtn != null)
                    {
                        eatBtn.onClick.AddListener(() => { HideAllPanels(); onEat?.Invoke(recipe); });
                        eatBtn.interactable = hasFood;
                    }
                }
            }
            
            var closeBtn = kitchenMenu.transform.Find("CloseButton")?.GetComponent<Button>();
            if (closeBtn != null) closeBtn.onClick.AddListener(HideAllPanels);
        }
        
        public void ShowRestaurantMenu(List<KitchenInteractable.Recipe> recipes, int baseCost, System.Action<KitchenInteractable.Recipe> onOrder)
        {
            // Similar to kitchen menu but with prices
        }
        
        // ============ JOB BOARD ============
        public void OpenJobBoard()
        {
            if (jobBoardMenu == null) return;
            jobBoardMenu.SetActive(true);
            
            RefreshJobBoard();
        }
        
        public void RefreshJobBoard()
        {
            if (jobBoardMenu == null) return;
            
            var container = jobBoardMenu.transform.Find("JobList");
            var template = container?.Find("JobTemplate")?.gameObject;
            
            if (container != null && template != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                var jobs = GameManager.Instance.JobSystem.GetAvailableJobs(GameManager.Instance.ActiveCharacter);
                
                foreach (var job in jobs)
                {
                    var item = Instantiate(template, container);
                    item.SetActive(true);
                    
                    var nameText = item.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var descText = item.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
                    var payText = item.transform.Find("PayText")?.GetComponent<TextMeshProUGUI>();
                    var startBtn = item.transform.Find("StartButton")?.GetComponent<Button>();
                    
                    if (nameText != null) nameText.text = job.jobName;
                    if (descText != null) descText.text = job.description;
                    if (payText != null) payText.text = $"₹{job.basePay}/day";
                    
                    if (startBtn != null)
                    {
                        startBtn.onClick.AddListener(() => 
                        { 
                            HideAllPanels(); 
                            GameManager.Instance.JobSystem.StartJob(job.jobType, GameManager.Instance.GetActiveController()); 
                        });
                    }
                }
            }
        }
        
        // ============ SHOP ============
        public void OpenShop(ShopInventory shop)
        {
            if (shopMenu == null || shop == null) return;
            shopMenu.SetActive(true);
            
            var container = shopMenu.transform.Find("ItemList");
            var template = container?.Find("ItemTemplate")?.gameObject;
            var titleText = shopMenu.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            
            if (titleText != null) titleText.text = shop.shopName;
            
            if (container != null && template != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                var player = GameManager.Instance.GetActiveController();
                
                foreach (var item in shop.GetItemsForSale())
                {
                    var itemObj = Instantiate(template, container);
                    itemObj.SetActive(true);
                    
                    var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var descText = itemObj.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
                    var priceText = itemObj.transform.Find("PriceText")?.GetComponent<TextMeshProUGUI>();
                    var buyBtn = itemObj.transform.Find("BuyButton")?.GetComponent<Button>();
                    var iconImage = itemObj.transform.Find("Icon")?.GetComponent<Image>();
                    
                    if (nameText != null) nameText.text = item.displayName;
                    if (descText != null) descText.text = item.description;
                    
                    int price = shop.GetPrice(item.itemID, player);
                    if (priceText != null) priceText.text = $"₹{price}";
                    
                    if (buyBtn != null)
                    {
                        bool canAfford = shop.CanAfford(item.itemID, player);
                        buyBtn.interactable = canAfford;
                        buyBtn.onClick.AddListener(() => 
                        { 
                            if (shop.PurchaseItem(item.itemID, player))
                                RefreshShop(shop);
                        });
                    }
                }
            }
        }
        
        private void RefreshShop(ShopInventory shop)
        {
            OpenShop(shop); // Re-open to refresh
        }
        
        // ============ MINIGAMES ============
        public void StartMopMinigame(int repeats, System.Action<bool> onStep)
        {
            if (mopMinigamePanel == null) return;
            mopMinigamePanel.SetActive(true);
            currentBoolCallback = onStep;
            
            // Setup swipe detection for mopping
            var swipeArea = mopMinigamePanel.transform.Find("SwipeArea");
            if (swipeArea != null)
            {
                var swipeHandler = swipeArea.GetComponent<SwipeHandler>() ?? swipeArea.gameObject.AddComponent<SwipeHandler>();
                swipeHandler.Initialize(SwipeDirection.LeftRight, repeats, OnMinigameStep);
            }
        }
        
        public void StartDustMinigame(int repeats, System.Action<bool> onStep)
        {
            if (dustMinigamePanel == null) return;
            dustMinigamePanel.SetActive(true);
            currentBoolCallback = onStep;
            
            var tapArea = dustMinigamePanel.transform.Find("TapArea");
            if (tapArea != null)
            {
                var tapHandler = tapArea.GetComponent<TapHandler>() ?? tapArea.gameObject.AddComponent<TapHandler>();
                tapHandler.Initialize(repeats, OnMinigameStep);
            }
        }
        
        public void StartTrashMinigame(int repeats, System.Action<bool> onStep)
        {
            if (trashMinigamePanel == null) return;
            trashMinigamePanel.SetActive(true);
            currentBoolCallback = onStep;
            
            var dragArea = trashMinigamePanel.transform.Find("DragArea");
            if (dragArea != null)
            {
                var dragHandler = dragArea.GetComponent<DragHandler>() ?? dragArea.gameObject.AddComponent<DragHandler>();
                dragHandler.Initialize(repeats, OnMinigameStep);
            }
        }
        
        public void StartOrganizeMinigame(int repeats, System.Action<bool> onStep)
        {
            if (organizeMinigamePanel == null) return;
            organizeMinigamePanel.SetActive(true);
            currentBoolCallback = onStep;
            
            // Drag and drop organization
        }
        
        public void StartPickpocketMinigame(int stealthLevel, System.Action<bool, int> onResult)
        {
            if (pickpocketMinigamePanel == null) return;
            pickpocketMinigamePanel.SetActive(true);
            currentMinigameCallback = onResult;
            
            // Timing-based minigame - stop meter in green zone
            var meter = pickpocketMinigamePanel.transform.Find("Meter");
            if (meter != null)
            {
                var meterScript = meter.GetComponent<MeterMinigame>() ?? meter.gameObject.AddComponent<MeterMinigame>();
                float difficulty = 1f - (stealthLevel - 1) * 0.1f;
                meterScript.Initialize(difficulty, OnPickpocketComplete);
            }
        }
        
        private void OnPickpocketComplete(bool success, int quality)
        {
            int stolen = success ? Random.Range(200, 2000) * quality : 0;
            currentMinigameCallback?.Invoke(success, stolen);
            HideAllPanels();
        }
        
        public void StartLockpickMinigame(int stealthLevel, System.Action<bool> onResult)
        {
            if (lockpickMinigamePanel == null) return;
            lockpickMinigamePanel.SetActive(true);
            currentBoolCallback = onResult;
            
            // Rotate lockpick to find sweet spot
            var lockpick = lockpickMinigamePanel.transform.Find("Lockpick");
            if (lockpick != null)
            {
                var lockpickScript = lockpick.GetComponent<LockpickMinigame>() ?? lockpick.gameObject.AddComponent<LockpickMinigame>();
                lockpickScript.Initialize(stealthLevel, OnLockpickComplete);
            }
        }
        
        private void OnLockpickComplete(bool success)
        {
            currentBoolCallback?.Invoke(success);
            HideAllPanels();
        }
        
        public void StartWireCutMinigame(int intelligence, System.Action<bool> onResult)
        {
            if (wireCutMinigamePanel == null) return;
            wireCutMinigamePanel.SetActive(true);
            currentBoolCallback = onResult;
            
            // Cut correct wires in sequence
            var wires = wireCutMinigamePanel.transform.Find("Wires");
            if (wires != null)
            {
                var wireScript = wires.GetComponent<WireCutMinigame>() ?? wires.gameObject.AddComponent<WireCutMinigame>();
                wireScript.Initialize(intelligence, OnWireCutComplete);
            }
        }
        
        private void OnWireCutComplete(bool success)
        {
            currentBoolCallback?.Invoke(success);
            HideAllPanels();
        }
        
        public void StartVaultHackMinigame(int intelligence, System.Action<bool> onResult)
        {
            if (vaultHackMinigamePanel == null) return;
            vaultHackMinigamePanel.SetActive(true);
            currentBoolCallback = onResult;
            
            // Number/pattern matching
            var hack = vaultHackMinigamePanel.transform.Find("HackInterface");
            if (hack != null)
            {
                var hackScript = hack.GetComponent<VaultHackMinigame>() ?? hack.gameObject.AddComponent<VaultHackMinigame>();
                hackScript.Initialize(intelligence, OnVaultHackComplete);
            }
        }
        
        private void OnVaultHackComplete(bool success)
        {
            currentBoolCallback?.Invoke(success);
            HideAllPanels();
        }
        
        public void StartCookingRhythmGame(int intelligence, System.Action<bool, int> onComplete)
        {
            if (cookingRhythmPanel == null) return;
            cookingRhythmPanel.SetActive(true);
            currentMinigameCallback = onComplete;
            
            var rhythm = cookingRhythmPanel.transform.Find("RhythmGame");
            if (rhythm != null)
            {
                var rhythmScript = rhythm.GetComponent<RhythmMinigame>() ?? rhythm.gameObject.AddComponent<RhythmMinigame>();
                rhythmScript.Initialize(intelligence, OnCookingComplete);
            }
        }
        
        private void OnCookingComplete(bool success, int quality)
        {
            currentMinigameCallback?.Invoke(success, quality);
            HideAllPanels();
        }
        
        public void StartTeachingMinigame(System.Action<bool> onComplete)
        {
            if (teachingMinigamePanel == null) return;
            teachingMinigamePanel.SetActive(true);
            currentBoolCallback = onComplete;
            
            // Drag knowledge to student
        }
        
        public void StartSortingMinigame(System.Action<bool> onComplete)
        {
            if (sortingMinigamePanel == null) return;
            sortingMinigamePanel.SetActive(true);
            currentBoolCallback = onComplete;
            
            // Drag items to correct categories
        }
        
        public void StartLaundryMinigame(System.Action<bool> onComplete)
        {
            if (laundryMinigamePanel == null) return;
            laundryMinigamePanel.SetActive(true);
            currentBoolCallback = onComplete;
            
            // Swipe patterns for folding
        }
        
        public void StartDialogueMinigame(System.Action<bool, int> onComplete)
        {
            if (dialogueMinigamePanel == null) return;
            dialogueMinigamePanel.SetActive(true);
            currentMinigameCallback = onComplete;
            
            // Choose correct dialogue options
        }
        
        public void ShowQuestion(Question question, System.Action<int> onAnswer)
        {
            if (questionPanel == null) return;
            questionPanel.SetActive(true);
            currentIntCallback = onAnswer;
            
            var questionText = questionPanel.transform.Find("QuestionText")?.GetComponent<TextMeshProUGUI>();
            var optionsContainer = questionPanel.transform.Find("Options");
            
            if (questionText != null) questionText.text = question.text;
            
            if (optionsContainer != null)
            {
                for (int i = 0; i < optionsContainer.childCount; i++)
                {
                    var btn = optionsContainer.GetChild(i).GetComponent<Button>();
                    var txt = optionsContainer.GetChild(i).GetComponentInChildren<TextMeshProUGUI>();
                    
                    if (i < question.options.Length)
                    {
                        if (txt != null) txt.text = question.options[i];
                        if (btn != null)
                        {
                            int index = i;
                            btn.onClick.RemoveAllListeners();
                            btn.onClick.AddListener(() => { HideAllPanels(); onAnswer?.Invoke(index); });
                        }
                    }
                    else
                    {
                        optionsContainer.GetChild(i).gameObject.SetActive(false);
                    }
                }
            }
        }
        
        public void ShowFilingTask(FilingTask task, System.Action<bool> onSorted)
        {
            if (filingTaskPanel == null) return;
            filingTaskPanel.SetActive(true);
            currentBoolCallback = onSorted;
            
            var fileNameText = filingTaskPanel.transform.Find("FileNameText")?.GetComponent<TextMeshProUGUI>();
            var categoryButtons = filingTaskPanel.transform.Find("CategoryButtons");
            
            if (fileNameText != null) fileNameText.text = task.fileName;
            
            if (categoryButtons != null)
            {
                foreach (Transform btn in categoryButtons)
                {
                    var button = btn.GetComponent<Button>();
                    var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                    
                    if (button != null)
                    {
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => 
                        { 
                            bool correct = txt.text == task.category.ToString();
                            HideAllPanels(); 
                            onSorted?.Invoke(correct); 
                        });
                    }
                }
            }
        }
        
        private void OnMinigameStep(bool success)
        {
            currentBoolCallback?.Invoke(success);
        }
        
        // ============ HEIST UI ============
        public void ShowHeistHUD(HeistSystem.HeistPhase phase)
        {
            if (heistHUD == null) return;
            heistHUD.SetActive(true);
            UpdateHeistPhase(phase);
        }
        
        public void UpdateHeistPhase(HeistSystem.HeistPhase phase)
        {
            if (heistHUD == null) return;
            
            var phaseText = heistHUD.transform.Find("PhaseText")?.GetComponent<TextMeshProUGUI>();
            var progressBar = heistHUD.transform.Find("ProgressBar")?.GetComponent<Image>();
            
            if (phaseText != null)
            {
                phaseText.text = phase.ToString();
            }
        }
        
        public void UpdateHeistMoney(int collected)
        {
            if (heistHUD == null) return;
            
            var moneyText = heistHUD.transform.Find("MoneyText")?.GetComponent<TextMeshProUGUI>();
            if (moneyText != null)
            {
                moneyText.text = $"₹{collected:N0}";
            }
        }
        
        public void ShowHeistPreparationPrompt()
        {
            ShowNotification("Saturday! Heist day. Prepare at Ammu-Nation.", 5f);
        }
        
        public void OpenHeistPlanner()
        {
            if (heistPlannerMenu == null) return;
            heistPlannerMenu.SetActive(true);
            
            // Show checklist
        }
        
        // ============ TAXI HUD ============
        public void ShowTaxiHUD(int target)
        {
            // Show taxi HUD with passenger count
        }
        
        public void UpdateTaxiHUD(string status, int current, int target)
        {
            // Update taxi HUD
        }
        
        public void HideTaxiHUD() { }
        
        // ============ CLEANING HUD ============
        public void ShowCleaningHUD(int target)
        {
            // Show cleaning progress
        }
        
        public void UpdateCleaningHUD(string task, int current, int target)
        {
            // Update
        }
        
        public void HideCleaningHUD() { }
        
        // ============ TEACHING HUD ============
        public void ShowTeachingHUD(int target)
        {
            // Show teaching progress
        }
        
        public void HideTeachingHUD() { }
        
        // ============ STAFF HUD ============
        public void ShowStaffHUD(int target)
        {
            // Show filing progress
        }
        
        public void UpdateStaffHUD(int current, int target)
        {
            // Update
        }
        
        public void HideStaffHUD() { }
        
        // ============ PICKPOCKET HUD ============
        public void ShowPickpocketHUD(int target)
        {
            // Show pickpocket progress
        }
        
        public void UpdatePickpocketHUD(int current, int target)
        {
            // Update
        }
        
        public void HidePickpocketHUD() { }
        
        // ============ BURGLARY HUD ============
        public void ShowBurglaryHUD(int target)
        {
            // Show burglary progress
        }
        
        public void HideBurglaryHUD() { }
        
        // ============ PRISON JOB HUDS ============
        public void ShowPrisonKitchenHUD(int target) { }
        public void UpdatePrisonKitchenHUD(int current, int target) { }
        public void HidePrisonKitchenHUD() { }
        
        public void ShowPrisonTeachingHUD(int target) { }
        public void UpdatePrisonTeachingHUD(int current, int target) { }
        public void HidePrisonTeachingHUD() { }
        
        public void ShowPrisonLibraryHUD(int target) { }
        public void UpdatePrisonLibraryHUD(int current, int target) { }
        public void HidePrisonLibraryHUD() { }
        
        public void ShowPrisonLaundryHUD(int target) { }
        public void UpdatePrisonLaundryHUD(int current, int target) { }
        public void HidePrisonLaundryHUD() { }
        
        public void ShowPrisonSnitchHUD(int target) { }
        public void UpdatePrisonSnitchHUD(int current, int target) { }
        public void HidePrisonSnitchHUD() { }
        
        // ============ ENDING CUTSCENES ============
        public void PlayEndingCutscene(EndingType ending)
        {
            if (cutscenePanel == null) return;
            cutscenePanel.SetActive(true);
            
            string text = ending switch
            {
                EndingType.BoatEscape => "The boat cuts through the dark waves... Freedom awaits.",
                EndingType.CorruptOfficerDeal => "Kishan's contacts work fast. New names, new lives.",
                EndingType.StayInCity => "The city swallows them whole. Ghosts in their own home.",
                _ => "The end."
            };
            
            if (cutsceneText != null) cutsceneText.text = text;
        }
        
        // ============ UTILITY ============
        public void HideAllPanels()
        {
            var panels = new GameObject[] 
            {
                sleepMenu, sofaMenu, tvChannelMenu, kitchenMenu, jobBoardMenu, shopMenu,
                atmMenu, inventoryMenu, characterMenu, mapMenu, pauseMenu, heistPlannerMenu,
                heistHUD, mopMinigamePanel, dustMinigamePanel, trashMinigamePanel, organizeMinigamePanel,
                pickpocketMinigamePanel, lockpickMinigamePanel, wireCutMinigamePanel, vaultHackMinigamePanel,
                cookingRhythmPanel, teachingMinigamePanel, sortingMinigamePanel, laundryMinigamePanel,
                dialogueMinigamePanel, questionPanel, filingTaskPanel, cutscenePanel
            };
            
            foreach (var panel in panels)
            {
                if (panel != null) panel.SetActive(false);
            }
        }
        
        public void OpenATM()
        {
            if (atmMenu == null) return;
            atmMenu.SetActive(true);
            
            // Setup deposit/withdraw buttons
        }
        
        public void OpenInventory()
        {
            if (inventoryMenu == null) return;
            inventoryMenu.SetActive(true);
            RefreshInventory();
        }
        
        public void RefreshInventory()
        {
            var player = GameManager.Instance.GetActiveController();
            var container = inventoryMenu.transform.Find("ItemGrid");
            var template = container?.Find("ItemTemplate")?.gameObject;
            
            if (container != null && template != null && player != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                foreach (var item in player.Inventory)
                {
                    var itemObj = Instantiate(template, container);
                    itemObj.SetActive(true);
                    
                    var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
                    var useBtn = itemObj.transform.Find("UseButton")?.GetComponent<Button>();
                    var dropBtn = itemObj.transform.Find("DropButton")?.GetComponent<Button>();
                    
                    if (nameText != null) nameText.text = item.displayName;
                    if (countText != null) countText.text = $"x{item.quantity}";
                    
                    if (useBtn != null)
                    {
                        useBtn.onClick.AddListener(() => 
                        { 
                            // Use item logic
                        });
                    }
                    
                    if (dropBtn != null)
                    {
                        dropBtn.onClick.AddListener(() => 
                        { 
                            player.RemoveItem(item.itemID, 1);
                            RefreshInventory();
                        });
                    }
                }
            }
        }
        
        public void OpenCharacterMenu()
        {
            if (characterMenu == null) return;
            characterMenu.SetActive(true);
            RefreshCharacterMenu();
        }
        
        public void RefreshCharacterMenu()
        {
            var player = GameManager.Instance.GetActiveController();
            if (player == null) return;
            
            // Update stats display
            var statsContainer = characterMenu.transform.Find("Stats");
            if (statsContainer != null)
            {
                var statTexts = statsContainer.GetComponentsInChildren<TextMeshProUGUI>();
                // Update each stat
            }
            
            // Update skills
            var skillsContainer = characterMenu.transform.Find("Skills");
            if (skillsContainer != null)
            {
                // Show unlocked skills
            }
            
            // Update equipment
        }
    }
    
    // ============ MINIGAME HELPER COMPONENTS ============
    public class SwipeHandler : MonoBehaviour
    {
        public enum SwipeDirection { LeftRight, UpDown, Any }
        
        private SwipeDirection direction;
        private int targetRepeats;
        private int currentRepeats;
        private System.Action<bool> onStep;
        private Vector2 startPos;
        private bool isSwiping;
        
        public void Initialize(SwipeDirection dir, int repeats, System.Action<bool> callback)
        {
            direction = dir;
            targetRepeats = repeats;
            currentRepeats = 0;
            onStep = callback;
        }
        
        private void Update()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                
                if (touch.phase == TouchPhase.Began)
                {
                    startPos = touch.position;
                    isSwiping = true;
                }
                else if (touch.phase == TouchPhase.Ended && isSwiping)
                {
                    Vector2 delta = touch.position - startPos;
                    bool valid = false;
                    
                    switch (direction)
                    {
                        case SwipeDirection.LeftRight:
                            valid = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) && Mathf.Abs(delta.x) > 50f;
                            break;
                        case SwipeDirection.UpDown:
                            valid = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) && Mathf.Abs(delta.y) > 50f;
                            break;
                        case SwipeDirection.Any:
                            valid = delta.magnitude > 50f;
                            break;
                    }
                    
                    if (valid)
                    {
                        currentRepeats++;
                        onStep?.Invoke(true);
                        
                        if (currentRepeats >= targetRepeats)
                        {
                            Destroy(this);
                        }
                    }
                    else
                    {
                        onStep?.Invoke(false);
                    }
                    
                    isSwiping = false;
                }
            }
        }
    }
    
    public class TapHandler : MonoBehaviour
    {
        private int targetTaps;
        private int currentTaps;
        private System.Action<bool> onStep;
        private float lastTapTime;
        
        public void Initialize(int taps, System.Action<bool> callback)
        {
            targetTaps = taps;
            currentTaps = 0;
            onStep = callback;
        }
        
        private void Update()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    // Check if touch is on this object
                    if (GetComponent<Collider2D>() != null)
                    {
                        Vector2 touchPos = Camera.main.ScreenToWorldPoint(touch.position);
                        if (GetComponent<Collider2D>().OverlapPoint(touchPos))
                        {
                            currentTaps++;
                            onStep?.Invoke(true);
                            
                            if (currentTaps >= targetTaps)
                                Destroy(this);
                        }
                    }
                }
            }
        }
    }
    
    public class DragHandler : MonoBehaviour
    {
        private int targetDrags;
        private int currentDrags;
        private System.Action<bool> onStep;
        private Vector2 startPos;
        private bool isDragging;
        
        public void Initialize(int drags, System.Action<bool> callback)
        {
            targetDrags = drags;
            currentDrags = 0;
            onStep = callback;
        }
        
        private void Update()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                
                if (touch.phase == TouchPhase.Began)
                {
                    startPos = touch.position;
                    isDragging = true;
                }
                else if (touch.phase == TouchPhase.Ended && isDragging)
                {
                    Vector2 delta = touch.position - startPos;
                    if (delta.magnitude > 100f)
                    {
                        currentDrags++;
                        onStep?.Invoke(true);
                        
                        if (currentDrags >= targetDrags)
                            Destroy(this);
                    }
                    else
                    {
                        onStep?.Invoke(false);
                    }
                    
                    isDragging = false;
                }
            }
        }
    }
    
    public class MeterMinigame : MonoBehaviour
    {
        private float difficulty;
        private System.Action<bool, int> onComplete;
        private float meterPosition;
        private float meterSpeed;
        private bool movingRight = true;
        private bool completed = false;
        
        public void Initialize(float diff, System.Action<bool, int> callback)
        {
            difficulty = Mathf.Clamp01(diff);
            onComplete = callback;
            meterSpeed = 2f + difficulty * 3f;
        }
        
        private void Update()
        {
            if (completed) return;
            
            // Move meter
            meterPosition += (movingRight ? 1 : -1) * meterSpeed * Time.deltaTime;
            
            if (meterPosition >= 1f) { meterPosition = 1f; movingRight = false; }
            if (meterPosition <= 0f) { meterPosition = 0f; movingRight = true; }
            
            // Update visual
            var fill = transform.Find("Fill")?.GetComponent<Image>();
            if (fill != null) fill.fillAmount = meterPosition;
            
            // Check tap
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                completed = true;
                
                // Green zone is center 30%
                bool success = meterPosition > 0.35f && meterPosition < 0.65f;
                int quality = success ? Mathf.RoundToInt((1f - Mathf.Abs(meterPosition - 0.5f) * 2f) * 3f) : 0;
                
                onComplete?.Invoke(success, Mathf.Max(1, quality));
                Destroy(this);
            }
        }
    }
    
    public class LockpickMinigame : MonoBehaviour
    {
        private int stealthLevel;
        private System.Action<bool> onComplete;
        private float sweetSpot;
        private float currentAngle;
        private float tension;
        
        public void Initialize(int stealth, System.Action<bool> callback)
        {
            stealthLevel = stealth;
            onComplete = callback;
            sweetSpot = Random.Range(0.2f, 0.8f);
            tension = 0f;
        }
        
        private void Update()
        {
            // Rotate with touch drag
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Moved)
                {
                    currentAngle += touch.deltaPosition.x * 0.5f;
                    currentAngle = Mathf.Clamp(currentAngle, 0f, 360f);
                    
                    // Check tension
                    float normalized = currentAngle / 360f;
                    float diff = Mathf.Abs(normalized - sweetSpot);
                    
                    if (diff < 0.05f)
                    {
                        // Success!
                        onComplete?.Invoke(true);
                        Destroy(this);
                    }
                    else if (diff > 0.3f)
                    {
                        tension += Time.deltaTime;
                        if (tension > 3f)
                        {
                            // Lockpick broke
                            onComplete?.Invoke(false);
                            Destroy(this);
                        }
                    }
                }
            }
        }
    }
    
    public class WireCutMinigame : MonoBehaviour
    {
        private int intelligence;
        private System.Action<bool> onComplete;
        private List<Wire> wires = new List<Wire>();
        private int currentWire = 0;
        
        [System.Serializable]
        private class Wire
        {
            public string color;
            public bool shouldCut;
            public bool cut = false;
        }
        
        public void Initialize(int intel, System.Action<bool> callback)
        {
            intelligence = intel;
            onComplete = callback;
            
            // Generate wires based on intelligence
            int wireCount = 4 + (intelligence / 2);
            string[] colors = { "Red", "Blue", "Green", "Yellow", "Black", "White" };
            
            for (int i = 0; i < wireCount; i++)
            {
                wires.Add(new Wire 
                { 
                    color = colors[i % colors.Length], 
                    shouldCut = Random.value > 0.5f 
                });
            }
            
            // Create UI
            CreateWireUI();
        }
        
        private void CreateWireUI()
        {
            var container = transform.Find("WireContainer");
            var template = container?.Find("WireTemplate")?.gameObject;
            
            if (container != null && template != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                for (int i = 0; i < wires.Count; i++)
                {
                    var wire = wires[i];
                    var item = Instantiate(template, container);
                    item.SetActive(true);
                    
                    var colorImg = item.transform.Find("Color")?.GetComponent<Image>();
                    var cutBtn = item.transform.Find("CutButton")?.GetComponent<Button>();
                    
                    if (colorImg != null)
                    {
                        colorImg.color = GetColor(wire.color);
                    }
                    
                    if (cutBtn != null)
                    {
                        int index = i;
                        cutBtn.onClick.AddListener(() => CutWire(index));
                    }
                }
            }
        }
        
        private Color GetColor(string name)
        {
            return name switch
            {
                "Red" => Color.red,
                "Blue" => Color.blue,
                "Green" => Color.green,
                "Yellow" => Color.yellow,
                "Black" => Color.black,
                "White" => Color.white,
                _ => Color.gray
            };
        }
        
        private void CutWire(int index)
        {
            wires[index].cut = true;
            
            // Visual feedback
            var container = transform.Find("WireContainer");
            if (container != null && index < container.childCount)
            {
                var wireObj = container.GetChild(index).gameObject;
                wireObj.GetComponent<Image>().color = Color.gray;
            }
            
            currentWire++;
            
            if (currentWire >= wires.Count)
            {
                CheckResult();
            }
        }
        
        private void CheckResult()
        {
            bool success = true;
            foreach (var wire in wires)
            {
                if (wire.shouldCut != wire.cut)
                {
                    success = false;
                    break;
                }
            }
            
            onComplete?.Invoke(success);
            Destroy(this);
        }
    }
    
    public class VaultHackMinigame : MonoBehaviour
    {
        private int intelligence;
        private System.Action<bool> onComplete;
        private int[] code = new int[4];
        private int[] input = new int[4];
        private int currentDigit = 0;
        
        public void Initialize(int intel, System.Action<bool> callback)
        {
            intelligence = intel;
            onComplete = callback;
            
            // Generate code - higher intelligence = more hints
            for (int i = 0; i < 4; i++)
                code[i] = Random.Range(0, 10);
            
            CreateHackUI();
        }
        
        private void CreateHackUI()
        {
            var container = transform.Find("CodeDisplay");
            var template = container?.Find("DigitTemplate")?.gameObject;
            var keypad = transform.Find("Keypad");
            
            if (container != null && template != null)
            {
                foreach (Transform child in container)
                {
                    if (child != template.transform) Destroy(child.gameObject);
                }
                
                template.SetActive(false);
                
                for (int i = 0; i < 4; i++)
                {
                    var item = Instantiate(template, container);
                    item.SetActive(true);
                    
                    var text = item.transform.Find("DigitText")?.GetComponent<TextMeshProUGUI>();
                    if (text != null) text.text = "_";
                }
            }
            
            if (keypad != null)
            {
                for (int i = 0; i < keypad.childCount; i++)
                {
                    var btn = keypad.GetChild(i).GetComponent<Button>();
                    var txt = keypad.GetChild(i).GetComponentInChildren<TextMeshProUGUI>();
                    
                    if (btn != null && txt != null && int.TryParse(txt.text, out int digit))
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => InputDigit(digit));
                    }
                }
            }
        }
        
        private void InputDigit(int digit)
        {
            if (currentDigit >= 4) return;
            
            input[currentDigit] = digit;
            
            var container = transform.Find("CodeDisplay");
            if (container != null && currentDigit < container.childCount)
            {
                var text = container.GetChild(currentDigit).Find("DigitText")?.GetComponent<TextMeshProUGUI>();
                if (text != null) text.text = digit.ToString();
            }
            
            currentDigit++;
            
            if (currentDigit >= 4)
            {
                CheckCode();
            }
        }
        
        private void CheckCode()
        {
            bool success = true;
            for (int i = 0; i < 4; i++)
            {
                if (input[i] != code[i])
                {
                    success = false;
                    break;
                }
            }
            
            // Intelligence gives retry chance
            if (!success && intelligence >= 5 && Random.value < 0.3f)
            {
                success = true; // Lucky guess
            }
            
            onComplete?.Invoke(success);
            Destroy(this);
        }
    }
    
    public class RhythmMinigame : MonoBehaviour
    {
        private int intelligence;
        private System.Action<bool, int> onComplete;
        private List<float> beatTimes = new List<float>();
        private int currentBeat = 0;
        private float startTime;
        private int perfectHits = 0;
        private int goodHits = 0;
        
        public void Initialize(int intel, System.Action<bool, int> callback)
        {
            intelligence = intel;
            onComplete = callback;
            
            // Generate rhythm pattern
            int beats = 8 + intelligence;
            float interval = 60f / 120f; // 120 BPM
            
            for (int i = 0; i < beats; i++)
            {
                beatTimes.Add(i * interval + Random.Range(-0.1f, 0.1f));
            }
            
            startTime = Time.time;
            CreateRhythmUI();
        }
        
        private void CreateRhythmUI()
        {
            // Visual beat indicators
        }
        
        private void Update()
        {
            if (currentBeat >= beatTimes.Count)
            {
                EndGame();
                return;
            }
            
            float songTime = Time.time - startTime;
            float targetTime = beatTimes[currentBeat];
            float diff = songTime - targetTime;
            
            // Show upcoming beat
            if (diff > -0.5f && diff < 0.5f)
            {
                // Highlight current beat
            }
            
            if (diff > 0.3f)
            {
                // Missed beat
                currentBeat++;
            }
            
            // Check tap
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                diff = Mathf.Abs(songTime - targetTime);
                
                if (diff < 0.1f)
                    perfectHits++;
                else if (diff < 0.2f)
                    goodHits++;
                
                currentBeat++;
            }
        }
        
        private void EndGame()
        {
            int total = perfectHits + goodHits;
            float accuracy = (float)total / beatTimes.Count;
            bool success = accuracy > 0.5f;
            int quality = Mathf.RoundToInt(accuracy * 3f);
            
            onComplete?.Invoke(success, quality);
            Destroy(this);
        }
    }

                // === MISSING METHODS ADDED FOR COMPILATION ===
        
                public void UpdateCharacterUI() { }
                public void ShowDialogue(string speaker, string text, System.Action onNext = null) { }
                public void UpdateDialogue(string speaker, string text) { }
                public void HideDialogue() { }
        
                public void ShowSleepMenu(int hours, int heal, int stamina, System.Action onSleep, System.Action onRest) { }
                public void ShowSofaMenu(System.Action onSit, System.Action onWatchTV, System.Action onStand) { }
                public void ShowTVChannels() { }
                public void ShowTVChannelMenu(System.Collections.Generic.List<TVInteractable.TVChannel> channels, int currentIndex, System.Action<int> onChange, System.Action onClose) { }
                public void ShowKitchenMenu(System.Collections.Generic.List<KitchenInteractable.Recipe> recipes, NaitikAndNitish.Player.CharacterController player, System.Action<KitchenInteractable.Recipe> onCook, System.Action<KitchenInteractable.Recipe> onEat) { }
                public void ShowRestaurantMenu(System.Collections.Generic.List<KitchenInteractable.Recipe> recipes, int baseCost, System.Action<KitchenInteractable.Recipe> onOrder) { }
                public void OpenShop(NaitikAndNitish.World.ShopSystem shop) { }
                public void OpenJobBoard() { }
                public void OpenATM() { }
                public void OpenInventory() { }
                public void OpenCharacterMenu() { }
                public void OpenMissionPanel() { }
                public void OpenMap() { }
                public void OpenSettings() { }
                public void ShowNotification(string message, float duration = 3f) { }
                public void UpdatePaisaDisplay(int paisa) { }
                public void UpdateHealthDisplay(int current, int max) { }
                public void UpdateStaminaDisplay(float current, float max) { }
                public void ShowTaxiHUD(int target) { }
                public void UpdateTaxiHUD(string status, int current, int target) { }
                public void HideTaxiHUD() { }
                public void ShowCleaningHUD(int target) { }
                public void UpdateCleaningHUD(string task, int current, int target) { }
                public void HideCleaningHUD() { }
                public void ShowTeachingHUD(int target) { }
                public void UpdateTeachingHUD(int current, int target) { }
                public void HideTeachingHUD() { }
                public void ShowStaffHUD(int target) { }
                public void UpdateStaffHUD(int current, int target) { }
        public void HideStaffHUD() { }
        public void ShowPickpocketHUD(int target) { }
        public void UpdatePickpocketHUD(int current, int target) { }
        public void HidePickpocketHUD() { }
        public void ShowBurglaryHUD(int target) { }
        public void HideBurglaryHUD() { }
        public void ShowPrisonKitchenHUD(int target) { }
        public void UpdatePrisonKitchenHUD(int current, int target) { }
        public void HidePrisonKitchenHUD() { }
        public void ShowPrisonTeachingHUD(int target) { }
        public void UpdatePrisonTeachingHUD(int current, int target) { }
        public void HidePrisonTeachingHUD() { }
        public void ShowPrisonLibraryHUD(int target) { }
        public void UpdatePrisonLibraryHUD(int current, int target) { }
        public void HidePrisonLibraryHUD() { }
        public void ShowPrisonLaundryHUD(int target) { }
        public void UpdatePrisonLaundryHUD(int current, int target) { }
        public void HidePrisonLaundryHUD() { }
        public void ShowPrisonSnitchHUD(int target) { }
        public void UpdatePrisonSnitchHUD(int current, int target) { }
        public void HidePrisonSnitchHUD() { }
        public void ShowHeistHUD(HeistSystem.HeistPhase phase) { }
        public void UpdateHeistPhase(HeistSystem.HeistPhase phase) { }
        public void UpdateHeistMoney(int collected) { }
        public void ShowHeistPreparationPrompt() { }
        public void OpenHeistPlanner() { }
        public void PlayEndingCutscene(NaitikAndNitish.Core.EndingType ending) { }
        public void ShowEndingChoices() { }
        public void OnCharacterSwitched(NaitikAndNitish.Core.CharacterType type) { }
        public void UpdateAllHUD() { }
        public void TogglePause() { }
        public void OpenSettings() { }
        public void CloseSettings() { }
        
}