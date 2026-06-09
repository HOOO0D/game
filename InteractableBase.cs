using UnityEngine;

public abstract class InteractableBase : MonoBehaviour
{
    //所有能交互的物品都继承于抽象类
    public abstract void Interact(GameObject interactor);
}