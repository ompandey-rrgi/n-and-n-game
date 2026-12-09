using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using NaitikAndNitish.Core;
using NaitikAndNitish.UI;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class NPCDialogue : MonoBehaviour
    {
        [Header("NPC Info")]
        [SerializeField] private string npcName = "NPC";
        [SerializeField] private string npcTitle = "";
        [SerializeField] private Sprite portraitSprite;
        [SerializeField] private bool isEssential = false; // Can't be killed
        
        [Header("Dialogue")]
        [SerializeField] private DialogueNode startNode;
        [SerializeField] private List<DialogueNode> allNodes = new List<DialogueNode>();
        
        [Header("Quest")]
        [SerializeField] private bool givesQuest = false;
        [SerializeField] private string questID = "";
        [SerializeField] private JobType jobOffered = JobType.None;
        
        [Header("Shop")]
        [SerializeField] private ShopInventory shopInventory;
        
        private NaitikAndNitish.Player.CharacterController currentSpeaker;
        private DialogueNode currentNode;
        private bool isInDialogue = false;
        
        public void StartDialogue(NaitikAndNitish.Player.CharacterController player)
        {
            currentSpeaker = player;
            isInDialogue = true;
            currentNode = startNode;
            
            GameManager.Instance.UIManager.HideAllPanels();
            GameManager.Instance.UIManager.ShowDialogue(this);
        }
        
        public void EndDialogue()
        {
            isInDialogue = false;
            currentSpeaker = null;
            currentNode = null;
            GameManager.Instance.UIManager.HideAllPanels();
        }
        
        public DialogueNode GetCurrentNode() => currentNode;
        public string GetNPCName() => npcName;
        public string GetNPCTitle() => npcTitle;
        public Sprite GetPortrait() => portraitSprite;
        public bool IsInDialogue => isInDialogue;
        
        public void ChooseOption(int optionIndex)
        {
            if (currentNode == null || optionIndex >= currentNode.options.Count) return;
            
            var option = currentNode.options[optionIndex];
            
            // Check conditions
            if (!CheckConditions(option.conditions))
            {
                GameManager.Instance.UIManager.ShowNotification("Requirements not met.", 2f);
                return;
            }
            
            // Apply effects
            ApplyEffects(option.effects);
            
            // Move to next node
            if (!string.IsNullOrEmpty(option.nextNodeID))
            {
                currentNode = allNodes.Find(n => n.nodeID == option.nextNodeID);
            }
            else
            {
                EndDialogue();
            }
            
            // Refresh UI
            if (isInDialogue)
            {
                GameManager.Instance.UIManager.UpdateDialogue(this);
            }
        }
        
        private bool CheckConditions(List<DialogueCondition> conditions)
        {
            foreach (var condition in conditions)
            {
                if (!EvaluateCondition(condition))
                    return false;
            }
            return true;
        }
        
        private bool EvaluateCondition(DialogueCondition condition)
        {
            var player = currentSpeaker;
            if (player == null) return false;
            
            return condition.type switch
            {
                DialogueConditionType.HasItem => player.HasItem(condition.stringValue, condition.intValue),
                DialogueConditionType.StatLevel => player.Stats.GetStat(condition.statType) >= condition.intValue,
                DialogueConditionType.HasSkill => player.Skills.HasSkill(condition.skillType),
                DialogueConditionType.FinePaid => GameManager.Instance.FinePaid,
                DialogueConditionType.NitishReleased => GameManager.Instance.NitishReleased,
                DialogueConditionType.HeistPrepared => GameManager.Instance.HeistPrepared,
                DialogueConditionType.DayOfWeek => GameManager.Instance.WorldTime.day % 7 == condition.intValue,
                DialogueConditionType.TimeOfDay => GameManager.Instance.WorldTime.GetTimeOfDay() == (TimeOfDay)condition.intValue,
                DialogueConditionType.Reputation => GameManager.Instance.JobSystem.GetReputation(condition.stringValue) >= condition.intValue,
                DialogueConditionType.Flag => GameManager.Instance.GetFlag(condition.stringValue),
                _ => true
            };
        }
        
        private void ApplyEffects(List<DialogueEffect> effects)
        {
            foreach (var effect in effects)
            {
                switch (effect.type)
                {
                    case DialogueEffectType.GiveItem:
                        currentSpeaker.AddItem(effect.stringValue, effect.stringValue, effect.intValue);
                        break;
                    case DialogueEffectType.RemoveItem:
                        currentSpeaker.RemoveItem(effect.stringValue, effect.intValue);
                        break;
                    case DialogueEffectType.AddCash:
                        CharacterType ct = currentSpeaker is NaitikController ? CharacterType.Naitik : CharacterType.Nitish;
                        GameManager.Instance.AddCash(ct, effect.intValue);
                        break;
                    case DialogueEffectType.AddFineFund:
                        GameManager.Instance.AddFineFund(effect.intValue);
                        break;
                    case DialogueEffectType.AddStat:
                        currentSpeaker.AddStat(effect.statType, effect.intValue);
                        break;
                    case DialogueEffectType.UnlockSkill:
                        currentSpeaker.AddSkill(effect.skillType);
                        break;
                    case DialogueEffectType.SetFlag:
                        GameManager.Instance.SetFlag(effect.stringValue, true);
                        break;
                    case DialogueEffectType.StartJob:
                        GameManager.Instance.JobSystem.StartJob(effect.jobType, currentSpeaker);
                        EndDialogue();
                        break;
                    case DialogueEffectType.OpenShop:
                        GameManager.Instance.UIManager.OpenShop(shopInventory);
                        EndDialogue();
                        break;
                    case DialogueEffectType.TriggerHeist:
                        GameManager.Instance.PrepareHeist();
                        EndDialogue();
                        break;
                }
            }
        }
        
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 2f);
        }
    }
    
    [System.Serializable]
    public class DialogueNode
    {
        public string nodeID;
        public string dialogueText;
        public List<DialogueOption> options = new List<DialogueOption>();
    }
    
    [System.Serializable]
    public class DialogueOption
    {
        public string optionText;
        public List<DialogueCondition> conditions = new List<DialogueCondition>();
        public List<DialogueEffect> effects = new List<DialogueEffect>();
        public string nextNodeID;
    }
    
    [System.Serializable]
    public class DialogueCondition
    {
        public DialogueConditionType type;
        public StatType statType;
        public SkillType skillType;
        public string stringValue;
        public int intValue;
    }
    
    public enum DialogueConditionType
    {
        None,
        HasItem,
        StatLevel,
        HasSkill,
        FinePaid,
        NitishReleased,
        HeistPrepared,
        DayOfWeek,
        TimeOfDay,
        Reputation,
        Flag
    }
    
    [System.Serializable]
    public class DialogueEffect
    {
        public DialogueEffectType type;
        public StatType statType;
        public SkillType skillType;
        public JobType jobType;
        public string stringValue;
        public int intValue;
    }
    
    public enum DialogueEffectType
    {
        None,
        GiveItem,
        RemoveItem,
        AddCash,
        AddFineFund,
        AddStat,
        UnlockSkill,
        SetFlag,
        StartJob,
        OpenShop,
        TriggerHeist
    }
}