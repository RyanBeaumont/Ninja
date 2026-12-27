using UnityEngine;

public class BillboardScaler : MonoBehaviour
{

private Camera targetCamera;
private Vector3 baseScale;
public float referenceDistance;

private void Awake()
{
    targetCamera = Camera.main;
    baseScale = transform.localScale;
    //referenceDistance = Vector3.Distance(targetCamera.transform.position,transform.position);
        
}


public virtual void Update()
{
    transform.LookAt(transform.position + Camera.main.transform.forward);
}

private void LateUpdate()
{
    float distance = Vector3.Distance(
        targetCamera.transform.position,
        transform.position);

    transform.localScale = baseScale * (distance / referenceDistance);
}
}
