using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;
using System.Linq;
using Unity.VisualScripting;


public class Combatant : MonoBehaviour
{
    //Combat stats
    public int level;
    public float maxHp;
    public float hp;
    public float attack;
    public float defense;
    public float speed;
    public float psychic;
    public bool surprise = false;
    public float mp;
    public float maxMp;
    [HideInInspector] public GameObject hpBar;
    [HideInInspector] public Vector3 startPosition;
    public bool alive = true;
    Vector3 targetPosition;
    public DamageType[] resistances;
    public DamageType[] weaknesses;
    public List<DamageType> discoveredResistances = new List<DamageType>();
    public List<DamageType> discoveredWeaknesses = new List<DamageType>();

    //Misc
    public string combatantName;
    [HideInInspector] public float initiative = 0f;
    public List<StatusEffect> statusEffects = new List<StatusEffect>();
    public Animator copyAnimator = null;
    public bool endBattleOnKill = false;

    //Animation properties
    Transform model;
    RectTransform statusCanvas;
    Animator animator;
    public virtual void Start()
    {
        CapsuleCollider collider = GetComponentInChildren<CapsuleCollider>();
        if (collider != null)
        {
            LayerMask groundMask = LayerMask.GetMask("Ground");
            RaycastHit hit;
            if (Physics.Raycast(collider.transform.position + Vector3.up * 1f, Vector3.down, out hit, 4f, groundMask))
            {
                float halfHeight = collider.height / 2f;
                Vector3 newPosition = hit.point + Vector3.up * halfHeight;
                collider.transform.position = newPosition;
                Debug.Log($"Adjusted {combatantName}'s position to {newPosition}");
            }
        }
        animator = GetComponentInChildren<Animator>();
        startPosition = transform.position;
        targetPosition = startPosition;
        defense = 1f; //Now a multiplier
        statusCanvas = transform.Find("StatusCanvas").GetComponent<RectTransform>();

        
    }

    public virtual void EndTurn()
    {
        decreaseStatusEffects(statusUpdate: StatusUpdate.TurnEnd);
    }

    public virtual float TakeDamage(Combatant caller, float baseDamage, DamageType damageType, int triggerStatusEffect)
    {
        if(!alive) return 0f;
        var strong = false;
        if(caller == null)return 0f;
        //Damage = BaseDamage × (Attack / AttackBaseline) × (K / (Defense + K))
        var defenseMultiplier = damageType == DamageType.None ? 1f : EvaluateStatFormula("DEF");
        baseDamage = Mathf.Abs(baseDamage * defenseMultiplier);
        var damageNumber = Instantiate(Resources.Load<GameObject>("DamageNumber"), transform.position, Quaternion.identity);
        var damageText = damageNumber.GetComponentInChildren<TMP_Text>();
        var armorEffect = HasStatusEffect("Armor");
        if(armorEffect != null){baseDamage -= armorEffect.amount;}
        var color = Color.yellow;
        if(damageType == DamageType.Bludgeoning) color = Color.red;
        if(damageType == DamageType.Psychic) color = Color.magenta;
        damageText.color = color;
        damageText.text = "";
        //1 in 20 chance to crit
        /*if(UnityEngine.Random.Range(1,21) == 1)
        {
            baseDamage *= 1.5f;
            damageText.text += "CRIT! ";
            damageText.color = Color.yellow;
        }
        */
        if(resistances != null && System.Array.Exists(resistances, element => element == damageType) && HasStatusEffect("Weak")==null)
        {
            baseDamage *= 0.5f; //Take half damage
            damageText.text += " Ineffective! ";
            AudioManager.Instance.PlaySoundEffect("Anvil",Random.Range(0.9f,1.1f));
            if(!discoveredResistances.Contains(damageType)) discoveredResistances.Add(damageType);
        }
        if((weaknesses != null && System.Array.Exists(weaknesses, element => element == damageType)) || (HasStatusEffect("Weak") != null && damageType != DamageType.None)) //The ninja can't get infinite extra attacks
        {
            baseDamage *= 1.2f; //Take 1.5x damage
            damageText.text += " EFFECTIVE! ";
            //spawn blood fx
            var blood = Instantiate(Resources.Load<GameObject>("Particles/Blood"),transform);
            if(!discoveredWeaknesses.Contains(damageType)&& System.Array.Exists(weaknesses, element => element == damageType)) discoveredWeaknesses.Add(damageType);
            Destroy(blood,0.5f);

            //Crit bonus
            if(caller is PlayerCombatant p)
            {
                //Make character draw a CRITICAL HIT card
                var character = YourParty.instance.GetPartyMember(p.combatantName);
                if(character != null)
                {
                    Card criticalCard = CardDatabase.Instance.GetCardByName("Critical Hit");
                    if(criticalCard != null && this is EnemyCombatant && !p.criticalHitTargetsThisTurn.Contains(this))
                    {
                        p.hand.Add(criticalCard);
                        p.criticalHitTargetsThisTurn.Add(this);
                        GameManager.Instance.ShowMessage($"<color=green>{p.combatantName} draws a CRITICAL HIT card!</color>");
                    }
                }

                var se = caller.HasStatusEffect("Flurry");
                if(se != null)
                {
                   //Additional damage action
                    var action = new DamageAction()
                    {
                        caller = p,
                        damage = "5*LEVEL",
                        hits = 1,
                        damageType = DamageType.None,
                        animation = "SwordBackhand",
                        text = $"{p.combatantName} gets an extra attack on crit!"
                    };
                    BattleManager.Instance.actionQueue.Insert(0,action);
                }
                se = caller.HasStatusEffect("DrawOnCrit");
                if(se != null)
                {
                    if(caller is PlayerCombatant playerCombatant)
                    {
                        playerCombatant.DrawCards((int)se.amount);
                        GameManager.Instance.ShowMessage($"{p.combatantName} draws {se.amount} on crit!");
                    }
                }
                se = caller.HasStatusEffect("GainMPOnCrit");
                if(se != null)
                {
                    if(caller is PlayerCombatant playerCombatant)
                    {
                        playerCombatant.GainMP((int)se.amount);
                         GameManager.Instance.ShowMessage($"{p.combatantName} gains {se.amount} MP on crit!");
                    }
                }
            }

            AudioManager.Instance.PlaySoundEffect("OrchestraHit",Random.Range(0.9f,1.1f));
            damageText.color = color;
            strong = true;
        }
        damageText.text += Mathf.RoundToInt(baseDamage).ToString();
        hp -= baseDamage;
        hp = Mathf.Round(hp);
        if(hp <= 0)
        {
            var skull = Instantiate(Resources.Load<GameObject>("Particles/Skull"), transform.position, Quaternion.identity);
            BattleManager.Instance.RemoveCombatant(this);
            GameManager.Instance.ShowMessage($"<color=red>{combatantName} has been defeated!</color>");
            AudioManager.Instance.PlaySoundEffect("Explosion");
            if(animator != null) animator.Play("Launcher");
            alive = false;
            if(caller != null && caller != this){
            StatusEffect rocket = caller.HasStatusEffect("Rocket Fist");
            if(rocket != null && caller.alive)
            {
                caller.ApplyStatusEffect(CardDatabase.Instance.getStatusEffect("Rocket Fist Damage"));
                GameManager.Instance.ShowMessage($"Rocket Fist got a kill and is now up to +{caller.HasStatusEffect("Rocket Fist Damage").amount} damage");
            }
            }
            OnDeath();
        }

        var statusesToRemove = new List<string>();
        //repeat triggerStatusEffect times:
        if(baseDamage >= 50){
            for (int i = 0; i < triggerStatusEffect; i++)
            {
                for (int j = statusEffects.Count - 1; j >= 0; j--)
                {
                    var thisEffect = statusEffects[j];
                    if (thisEffect.removeOnHit)
                    {
                        statusesToRemove.Add(thisEffect.name);
                        switch(thisEffect.name)
                        {
                            case "Off-Balance":
                               //Create bonus damage action
                               var action = new SelfDamageAction()
                               {
                                   caller = this,
                                   damage = $"{Mathf.Round(baseDamage*thisEffect.amount)}",
                                   damageType = DamageType.None,
                                   animation = "Launcher",
                                   text = "Target takes " + Mathf.Round(baseDamage*thisEffect.amount) + " Off-Balance damage"
                               };
                               BattleManager.Instance.actionQueue.Add(action);
                            break;
                            case "Concussed":
                               //stun
                               var stunEffect = CardDatabase.Instance.getStatusEffect("Stunned");
                               ApplyStatusEffect(stunEffect);
                               GameManager.Instance.ShowMessage($"{combatantName} is stunned!");
                            break;
                            case "Armor":
                               //stun
                               var weakEffect = CardDatabase.Instance.getStatusEffect("Weak");
                               weakEffect.removeOnHit = true;
                               ApplyStatusEffect(weakEffect);
                               GameManager.Instance.ShowMessage($"{combatantName} is weak to the next attack!");
                            break;
                            case "DrawOnHit":
                               if(caller is PlayerCombatant p) p.DrawCards((int)thisEffect.amount);
                               GameManager.Instance.ShowMessage($"Smart! {combatantName} draws {(int)thisEffect.amount}");
                            break;
                            case "Target Nuts":
                                if(caller is PlayerCombatant player)
                                {
                                    player.hand.Add(CardDatabase.Instance.GetCardByName("Critical Hit"));
                                    player.hand.Add(CardDatabase.Instance.GetCardByName("Critical Hit"));
                                }
                               GameManager.Instance.ShowMessage($"{combatantName} takes it TO THE NUTS!");
                            break;
                        }
                    }
                }
            }
        }
        

        foreach (var effectName in statusesToRemove)
        {
            RemoveStatusEffect(effectName);
        }

        if (strong) //Check for exposed
        {
            if (HasStatusEffect("Exposed") != null)
            {
                ApplyStatusEffect(CardDatabase.Instance.getStatusEffect("Off-Balance"));
            }
        }

        if(HasStatusEffect("Lifesteal") != null && caller != null)
        {
            caller.Heal(baseDamage);
        }

        if(HasStatusEffect("Choking") != null) //Stop the choke
        {
            RemoveStatusEffect("Choking");
            foreach(Combatant c in BattleManager.Instance.combatants)
            {
                c.RemoveStatusEffect("Choked");
            }
        }
        
        return baseDamage;
    }

    public virtual void OnDeath()
    {
        if (endBattleOnKill)
        {
            BattleManager.Instance.Win(true);
            AudioManager.Instance.PlaySoundEffect("explosion");
        }
        if(HasStatusEffect("Choked") != null)
        {
            foreach(Combatant c in BattleManager.Instance.combatants) c.RemoveStatusEffect("Choking");
        }
        if(HasStatusEffect("Death Bomb") != null)
        {
            GameManager.Instance.ShowMessage($"{combatantName} EXPLODES!");
            BattleManager.Instance.SelectTargets(
                BattleManager.Instance.combatants
                    .Where(c => c is EnemyCombatant && c.alive)
                    .ToList());
            BattleManager.Instance.actionQueue.Insert(0, new DeathBombAction()
            {
                caller = this,
                damage = "50",
                damageType = DamageType.Bludgeoning,
                hits = 1,
                allowDeadCaller = true,
                text = "The DEATH BOMB explodes!"
            });
        }
        else
        {
             if(this is PlayerCombatant){
            YourParty.instance.GetPartyMember(combatantName).alive = false;
        }
        else
        {
            Invoke("DieForReal", 3f);
        }
        }
    }

    void DieForReal()
    {
        SetTargetPosition(transform.position + Vector3.down * 2f);
        Destroy(gameObject,1f);
    }

    public virtual void Update()
    {
        //Smoothly move to target position
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * 10f);
    }

    public void ReturnToStartPosition()
    {
        targetPosition = startPosition;
    }
    public void SetTargetPosition(Vector3 newPosition)
    {
        targetPosition = newPosition;
    }

    public void Heal(float amount)
    {
        if(alive){
        hp += amount;
        if (hp > maxHp) hp = maxHp;
         var damageNumber = Instantiate(Resources.Load<GameObject>("DamageNumber"), transform.position, Quaternion.identity);
        var damageText = damageNumber.GetComponentInChildren<TMP_Text>();
        damageText.text = $"+{Mathf.RoundToInt(amount)}";
        damageText.color = Color.green;
        var particleeffect = Instantiate(Resources.Load<GameObject>("Particles/Health"), transform);
        }
        else
        {
            GameManager.Instance.ShowMessage("Can't Heal a Dead Hero");
        }
    }

    public void GainMP(float amount)
    {
        mp += amount;
        if (mp > maxMp) mp = maxMp;
        if(mp < 0) mp = 0;
         var damageNumber = Instantiate(Resources.Load<GameObject>("DamageNumber"), transform.position, Quaternion.identity);
        var damageText = damageNumber.GetComponentInChildren<TMP_Text>();
        damageText.text = $"{Mathf.RoundToInt(amount)}";
        damageText.color = Color.magenta;
        var particleeffect = Instantiate(Resources.Load<GameObject>("Particles/MP"), transform);
    }

    public float PlayAnimation(string animationName)
    {
        if(animator == null || string.IsNullOrEmpty(animationName) || alive == false) return 0.1f;
        animator.Play(animationName,0,0f);
        
        if(copyAnimator != null)
        {
            copyAnimator.Play(animationName,0,0f);
        }
        return animator.GetCurrentAnimatorStateInfo(0).length * speed;
    }

     public float RestartAnimation()
    {
        if(animator == null) return 0.1f;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        animator.Play(state.fullPathHash, 0, 0f);
        return animator.GetCurrentAnimatorStateInfo(0).length;
    }


    public void ApplyStatusEffect(StatusEffect effect)
    {
        if(effect == null) return;
        if(effect.name == "") return;
        if(effect.name == null) return;

        if (HasStatusEffect("Linked") != null)
        {
            foreach(Combatant c in BattleManager.Instance.combatants)
            {
                if(c.CompareTag(gameObject.tag) && c != this && c.HasStatusEffect("Linked") == null) //Only chain to non-linked targets
                {
                    c.ApplyStatusEffect(effect);
                }
            }
        }

        if(effect.particleEffect != null)
        {
            var fx = Instantiate(effect.particleEffect, transform);
            Destroy(fx, 2f);
        }

        //Check if effect is already applied
        var existingEffect = statusEffects.Find(e => e.name == effect.name);
        if(existingEffect != null)
        {
            //Refresh duration
            existingEffect.duration = effect.duration;
            existingEffect.amount += effect.amount;
        }
        else
        {
            statusEffects.Add(effect);
        }
        GameManager.Instance.ShowMessage($"<color=red>{combatantName} is affected by {effect.name}</color>");
        UpdateStatusVisuals();
    }

    public void RemoveStatusEffect(string effectName) //blank effectName removes all effects
    {
        if(effectName == "")
            statusEffects.RemoveAll(e => e.name != "Equipment");
        else
            statusEffects.RemoveAll(e => e.name == effectName);
        UpdateStatusVisuals();
    }

    public void decreaseStatusEffects(StatusUpdate statusUpdate)
    {
        for (int i = statusEffects.Count - 1; i >= 0; i--)
        {
            var effect = statusEffects[i];
            if(effect.statusUpdate != statusUpdate) continue; //Only update the correct type
            if(effect.name == "Shamed") // || effect.name == "Suplex
            {
                effect.amount --;
                if(effect.amount <= 0) statusEffects.Remove(effect);
            }
            if(effect.duration != -1)
                effect.duration--;
        }
        statusEffects.RemoveAll(e => e.duration <= 0 && e.duration != -1);
        UpdateStatusVisuals();
    }

    public virtual bool StartTurn()
    {
        bool success = true;
        if(HasStatusEffect("Shamed") != null)
        {
            var poison = HasStatusEffect("Shamed");

            BattleManager.Instance.actionQueue.Add(new SelfDamageAction()
            {
               caller = this,
               animation = "IdleDrunk",
               text =  $"{combatantName} takes {Mathf.Abs(6*poison.amount)} damage from poison",
               damage = $"{Mathf.Abs(6*poison.amount)}",
               damageType = DamageType.None,
            });
            if(hp <= 0){
                BattleManager.Instance.actionQueue.Add(new StunAction()
                {
                    caller = this,
                    animation = "Defeated",
                });
            return false;
            }
        }
         if(HasStatusEffect("Stunned") != null)
        {
            BattleManager.Instance.actionQueue.Add(new StunAction()
            {
                caller = this,
                animation = "Defeated",
            });
            GameManager.Instance.ShowMessage($"<color=red>{combatantName} is stunned and cannot move!");
            success = false;
        }

        decreaseStatusEffects(statusUpdate: StatusUpdate.TurnStart);
        //decrease all players' status effects that have statusUpdate = CallerTurnStart and this is the caller
        foreach(Combatant c in BattleManager.Instance.combatants)
        {
            foreach(var effect in c.statusEffects)
            {
                if(effect.statusUpdate == StatusUpdate.CallerTurnStart && effect.caller == this)
                {
                    c.decreaseStatusEffects(StatusUpdate.CallerTurnStart);
                }
            }
        }
        return success;
    }

    void UpdateStatusVisuals()
    {
        foreach(Transform child in statusCanvas) Destroy(child.gameObject);
        foreach(var effect in statusEffects)
        {
            if(effect.name == "Equipment") continue;
            var statusIcon = Instantiate(Resources.Load<GameObject>("StatusEffect"), statusCanvas);
            var iconImage = statusIcon.GetComponent<UnityEngine.UI.Image>();
            var sprite = effect.sprite;
            if(sprite == null) sprite = Resources.Load<Sprite>($"Sprites/{effect.name}");
            iconImage.sprite = sprite;
            TMP_Text durationText = statusIcon.GetComponentInChildren<TMP_Text>();
            if(effect.amount > 1) {durationText.text = effect.amount.ToString();}
            else if(effect.amount != 0 && effect.amount != 1) durationText.text = $"{effect.amount*100}%";
            else if(effect.amount == 1 && effect.duration != -1) {durationText.text = $"{effect.duration}t";}
            else durationText.text = "";
        }
    }

    float GetStat(string statName)
    {
        float baseValue = statName switch
        {
            "ATK" => attack,
            "DEF" => defense,
            "PSY" => psychic,
            "SPD" => speed,
            "MAXHP" => maxHp,
            "HP" => hp,
            "LEVEL" => level,
            "MP" => mp,
            "MAXMP" => maxMp,
            "LOW" => GetStat("ATK")*0.05f,
            "MED" => GetStat("ATK")*0.107f,
            "HIGH" => GetStat("ATK")*0.214f,
            "LOWPSY" => GetStat("PSY")*0.05f,
            "MEDPSY" => GetStat("PSY")*0.107f,
            "HIGHPSY" => GetStat("PSY")*0.214f,

            _ => throw new System.Exception($"Unknown stat: {statName}")
        };

        //Apply status effect modifiers
        foreach(var effect in statusEffects)
        {
            if(effect.stat == statName)
            {
                if(effect.additive){
                    baseValue += effect.amount;
                    Debug.Log($"Applying additive effect {effect.name} to {statName}: +{effect.amount}, new value: {baseValue}");
                }else
                    baseValue *= effect.amount;
            }
        }

        return baseValue;
    }

    public StatusEffect HasStatusEffect(string effectName)
    {
        return statusEffects.Find(e => e.name == effectName);
    }

    public float EvaluateStatFormula(string statFormula)
    {
        statFormula = Regex.Replace(statFormula,@"\b[A-Z]+\b",match => GetStat(match.Value).ToString());
        var dataTable = new System.Data.DataTable();
        var result = dataTable.Compute(statFormula, "");
        return System.Convert.ToSingle(result);
    }


}
