using UnityEngine;

public class ContainerInteractable : InteractableBase
{
    [Header("容器名称")]
    [SerializeField] private string containerName = "Container";

    [Header("容器UI，可不填")]
    [SerializeField] private GameObject containerPanel;

    [Header("打开容器时是否释放鼠标")]
    [SerializeField] private bool unlockCursorWhenOpen = true;

    private bool isOpen;

    public override void Interact(GameObject interactor)
    {
        isOpen = !isOpen;

        if (containerPanel != null)
        {
            containerPanel.SetActive(isOpen);
        }

        if (unlockCursorWhenOpen)
        {
            Cursor.lockState = isOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isOpen;
        }

        Debug.Log(containerName + (isOpen ? " 已打开" : " 已关闭"));
    }

    public bool IsOpen()
    {
        return isOpen;
    }
}