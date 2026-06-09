using System.Collections;
using UnityEngine;

public class DoorInteractable : InteractableBase
{
    [Header("门轴，如果不填，就使用当前物体自身")]
    [SerializeField] private Transform doorPivot;

    [Header("开门角度")]
    [SerializeField] private float openAngle = 90f;

    [Header("开关门速度")]
    [SerializeField] private float rotateSpeed = 6f;

    private bool isOpen;
    private Quaternion closedRotation;
    private Quaternion openedRotation;
    private Coroutine rotateCoroutine;

    private void Awake()
    {
        if (doorPivot == null)
        {
            doorPivot = this.transform;
        }

        closedRotation = doorPivot.localRotation;
        openedRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    public override void Interact(GameObject interactor)
    {
        isOpen = !isOpen;

        if (rotateCoroutine != null)
        {
            StopCoroutine(rotateCoroutine);
        }

        Quaternion targetRotation = isOpen ? openedRotation : closedRotation;
        rotateCoroutine = StartCoroutine(RotateDoor(targetRotation));
    }

    private IEnumerator RotateDoor(Quaternion targetRotation)
    {
        while (Quaternion.Angle(doorPivot.localRotation, targetRotation) > 0.1f)
        {
            doorPivot.localRotation = Quaternion.Lerp(
                doorPivot.localRotation,
                targetRotation,
                Time.deltaTime * rotateSpeed
            );

            yield return null;
        }

        doorPivot.localRotation = targetRotation;
        rotateCoroutine = null;
    }
}