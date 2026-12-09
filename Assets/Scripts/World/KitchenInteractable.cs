using System.Collections.Generic;
using System;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class KitchenInteractable : Interactable
    {
        [Header("Kitchen Settings")]
        [SerializeField] private List<Recipe> availableRecipes = new List<Recipe>();
        [SerializeField] private Transform cookPosition;
        [SerializeField] private Transform eatPosition;
        [SerializeField] private bool isRestaurantKitchen = false;
        [SerializeField] private int mealCost = 50;
        
        private bool isCooking = false;
        
        protected override void Awake()
        {
            base.Awake();
            interactionType = InteractionType.Kitchen;
            promptText = isRestaurantKitchen ? "Order Food" : "Cook / Eat";
            
            if (availableRecipes.Count == 0)
            {
                SetupDefaultRecipes();
            }
        }
        
        private void SetupDefaultRecipes()
        {
            availableRecipes.Add(new Recipe
            {
                name = "Simple Meal",
                description = "Basic nutrition",
                healthRestore = 30,
                staminaRestore = 20,
                ingredients = new List<string> { "food_basic" },
                cookTime = 5f,
                skillRequired = 0
            });
            
            availableRecipes.Add(new Recipe
            {
                name = "Hearty Stew",
                description = "Filling and nutritious",
                healthRestore = 60,
                staminaRestore = 40,
                ingredients = new List<string> { "food_meat", "food_veg", "food_spice" },
                cookTime = 15f,
                skillRequired = 2
            });
            
            availableRecipes.Add(new Recipe
            {
                name = "Gourmet Feast",
                description = "Maximum restoration",
                healthRestore = 100,
                staminaRestore = 80,
                ingredients = new List<string> { "food_premium_meat", "food_exotic_veg", "food_rare_spice", "food_wine" },
                cookTime = 30f,
                skillRequired = 5
            });
            
            availableRecipes.Add(new Recipe
            {
                name = "Quick Snack",
                description = "Fast energy boost",
                healthRestore = 10,
                staminaRestore = 30,
                ingredients = new List<string> { "food_snack" },
                cookTime = 2f,
                skillRequired = 0
            });
        }
        
        protected override void HandleKitchenInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            if (isRestaurantKitchen)
            {
                GameManager.Instance.UIManager.ShowRestaurantMenu(availableRecipes, mealCost,
                    (recipe) => OrderFood(player, recipe));
            }
            else
            {
                GameManager.Instance.UIManager.ShowKitchenMenu(availableRecipes, player,
                    (recipe) => StartCooking(player, recipe),
                    (recipe) => EatFood(player, recipe));
            }
            
            player.EndInteraction();
        }
        
        private void StartCooking(NaitikAndNitish.Player.CharacterController player, Recipe recipe)
        {
            // Check ingredients
            foreach (var ingredient in recipe.ingredients)
            {
                if (!player.HasItem(ingredient, 1))
                {
                    GameManager.Instance.UIManager.ShowNotification($"Missing ingredient: {ingredient}", 2f);
                    return;
                }
            }
            
            // Check skill
            int cookingSkill = player.Skills.HasSkill(SkillType.MasterChef) ? 5 : 
                              player.Skills.HasSkill(SkillType.Professor) ? 2 : 0;
            
            if (cookingSkill < recipe.skillRequired)
            {
                GameManager.Instance.UIManager.ShowNotification($"Cooking skill too low. Need level {recipe.skillRequired}", 2f);
                return;
            }
            
            // Consume ingredients
            foreach (var ingredient in recipe.ingredients)
            {
                player.RemoveItem(ingredient, 1);
            }
            
            // Start cooking animation
            if (cookPosition != null)
            {
                player.TeleportTo(cookPosition.position, cookPosition.rotation);
                player.GetComponent<Animator>()?.SetTrigger("Cook");
            }
            
            isCooking = true;
            GameManager.Instance.UIManager.ShowNotification($"Cooking {recipe.name}...", 2f);
            
            // Cooking timer
            Invoke(() => FinishCooking(player, recipe), recipe.cookTime);
        }
        
        private void FinishCooking(NaitikAndNitish.Player.CharacterController player, Recipe recipe)
        {
            isCooking = false;
            
            // Create cooked food item
            string foodID = $"cooked_{recipe.name.ToLower().Replace(" ", "_")}";
            player.AddItem(foodID, recipe.name, 1);
            
            GameManager.Instance.UIManager.ShowNotification($"{recipe.name} ready! Added to inventory.", 3f);
            
            // Cooking XP
            player.AddStat(StatType.Intelligence, 1);
        }
        
        private void EatFood(NaitikAndNitish.Player.CharacterController player, Recipe recipe)
        {
            string foodID = $"cooked_{recipe.name.ToLower().Replace(" ", "_")}";
            
            if (!player.HasItem(foodID, 1))
            {
                GameManager.Instance.UIManager.ShowNotification($"You don't have {recipe.name} cooked.", 2f);
                return;
            }
            
            // Consume food
            player.RemoveItem(foodID, 1);
            
            // Eat animation
            if (eatPosition != null)
            {
                player.TeleportTo(eatPosition.position, eatPosition.rotation);
                player.GetComponent<Animator>()?.SetTrigger("Eat");
            }
            
            // Restore health/stamina
            // player.Heal(recipe.healthRestore);
            // player.RestoreStamina(recipe.staminaRestore);
            
            GameManager.Instance.UIManager.ShowNotification($"Ate {recipe.name}. Health +{recipe.healthRestore}, Stamina +{recipe.staminaRestore}", 3f);
        }
        
        private void OrderFood(NaitikAndNitish.Player.CharacterController player, Recipe recipe)
        {
            CharacterType activeChar = GameManager.Instance.ActiveCharacter;
            int cost = mealCost + (recipe.healthRestore + recipe.staminaRestore) / 2;
            
            if (!GameManager.Instance.SpendCash(activeChar, cost))
            {
                GameManager.Instance.UIManager.ShowNotification($"Not enough cash! Need ₹{cost}", 2f);
                return;
            }
            
            // Instant eat
            if (eatPosition != null)
            {
                player.TeleportTo(eatPosition.position, eatPosition.rotation);
                player.GetComponent<Animator>()?.SetTrigger("Eat");
            }
            
            // player.Heal(recipe.healthRestore);
            // player.RestoreStamina(recipe.staminaRestore);
            
            GameManager.Instance.UIManager.ShowNotification($"Ordered {recipe.name} for ₹{cost}. Health +{recipe.healthRestore}, Stamina +{recipe.staminaRestore}", 3f);
        }
        
        [System.Serializable]
        public class Recipe
        {
            public string name;
            public string description;
            public int healthRestore;
            public int staminaRestore;
            public List<string> ingredients = new List<string>();
            public float cookTime;
            public int skillRequired;
        }
    }
}