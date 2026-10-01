using UnityEngine;

public class SceneLoadInteractable : ChainedInteractable
{
    public override void Interact(){
        CallNext();
    }
}
