using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class EnemyFinalBoss2 : EnemyCombatant
{

    public override void DefaultAttack()
    {
        
        ExtraAction();
        base.DefaultAttack();
    }

    /*
    public override float TakeDamage(Combatant caller, float baseDamage, DamageType damageType, int triggerStatusEffect=1)
    {
        float dmg = base.TakeDamage(caller, baseDamage, damageType, triggerStatusEffect);
        if(damageType != DamageType.None){
            if(weaknesses.Contains(damageType))
            {
                //remove the weakness
                weaknesses = weaknesses.Where(w => w != damageType).ToArray();
                discoveredWeaknesses.Remove(damageType);
            }
            if (!resistances.Contains(damageType))
            {
                //Add the resistance
                resistances = resistances.Concat(new DamageType[]{damageType}).ToArray();
                discoveredResistances.Add(damageType);
            }
        
        
            if(mp >= maxMp){
                var action = new SelfDamageAction()
                {
                    caller = this,
                    animation = "Burst",
                    targetType = TargetType.Self,
                    damage = "75",
                    damageType = DamageType.Psychic,
                    text = "Jade overloads with mana, taking psychic damage!"
                };
                BattleManager.Instance.actionQueue.Add(action);
                mp = maxMp-5;
            }
            else
            {
                var action = new GainMPAction()
                {
                    caller = this,
                    animation = "LibrarianIdle",
                    targetType = TargetType.Self,
                    mpAmount = "5",
                    text = "Jade absorbs mana and learns to resist that damage type!"
                };
                BattleManager.Instance.actionQueue.Add(action);
            }
        }

        return dmg;
    }
    */

    public void ExtraAction()
    {
        var action = new StatusEffectAction()
        {
            caller = this,
            animation = "GatherChi",
            targetType = TargetType.SingleAlly,
            statusEffect = CardDatabase.Instance.getStatusEffect("DoubleDamage"),
            text = "Jade's spirit gives an ally DOUBLE DAMAGE for their next turn!"
        };
        var action2 = new PurgeDebuffsAction()
        {
            caller = this,
            animation = "Meditate",
            targetType = TargetType.Self,
            text = "Jade's spirit meditates and purges all debuffs!"
        };
        var action3 = new StatusEffectAction()
        {
            caller = this,
            animation = "Rage",
            statusEffect = CardDatabase.Instance.getStatusEffect("Block"),
            targetType = TargetType.SingleAlly,
            text = "Jade's spirit shields an ally"
        };
        //choose one
        int choice = Random.Range(0,3);
        if(choice == 0)
            BattleManager.Instance.actionQueue.Add(action);
        else if(choice == 1)
            BattleManager.Instance.actionQueue.Add(action2);
        else if(choice == 2)
            BattleManager.Instance.actionQueue.Add(action3);
    }

    public void ManaDrain()
    {
        BattleManager.Instance.actionQueue.Add(new EnemyDrainAction()
        {
            caller = this,
            animation = "GatherChi",
            targetType = TargetType.AllEnemies,
            mpAmount = 80,
        });
    }

    public void SummonMinions()
    {
        List<GameObject> enemyPrefabs = new List<GameObject>()
        {
            Resources.Load<GameObject>("Enemies/SpartanGreenBelt"),
            Resources.Load<GameObject>("Enemies/UltimateShadow"),
            Resources.Load<GameObject>("Enemies/EnemyScorpion"),
            Resources.Load<GameObject>("Enemies/VengefulSword"),
        };
        for (int i = 0; i < 1 ; i++)
        {
            var summonAction = new SummonAction()
            {
                targetType = TargetType.None,
                animation = "Summon",
                summon = enemyPrefabs[Random.Range(0, enemyPrefabs.Count)],
            };
            BattleManager.Instance.actionQueue.Add(summonAction);
        }
    }
}
