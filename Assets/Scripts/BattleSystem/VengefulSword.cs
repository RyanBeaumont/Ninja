using UnityEngine;

public class VengefulSword : EnemyCombatant
{
    Combatant target = null;

    public override float TakeDamage(Combatant caller, float baseDamage, DamageType damageType, int triggerStatusEffect=1)
    {
        if(caller is PlayerCombatant){
            target = caller;
            GameManager.Instance.ShowMessage($"<color=yellow>{combatantName} now wants revenge on {caller.combatantName} </color>");
        }
        return base.TakeDamage(caller, baseDamage, damageType, triggerStatusEffect);
    }

    public override void DefaultAttack()
    {
        if(target != null && target.alive)
            Attack(null,target);
        else
            base.DefaultAttack();
    }
}
