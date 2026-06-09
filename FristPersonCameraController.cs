using System.Collections;
using System.Collections.Generic;
using UnityEditor.UI;
using UnityEngine;
using static UnityEditor.FilePathAttribute;

public class FristPersonCameraController : MonoBehaviour
{
    // 判断是否处于正在下蹲和正在站立状态
    private bool isSqautingDown;
    private bool isStandingUp;

    // 判断是否处于滑铲和滑铲跳（摄像机位置变换时期）状态
    private bool isSliding;
    private bool isSlidingJump;

    // 判断是否处于翻越状态，翻越是否结束
    private bool isVaulting;
    private bool isEndVaulting;

    // 判断是否处于攀爬状态，攀爬是否结束
    private bool isGrabbing;
    private bool isEndGrabbing;

    // 上一帧的玩家状态与本帧的玩家状态
    private PlayerState preState;
    private PlayerState currState;

    // 摄像机目标高度
    private float targetHeight;

    // PlayerController 的 gameObject
    public GameObject player;

    private void Start()
    {
        isSqautingDown = false;
        isStandingUp = false;
        isSliding = false;
        isSlidingJump = false;
        isVaulting = false;
        preState = PlayerState.Idle;
        currState = PlayerState.Idle;
        targetHeight = CameraData.Data.StandingCameraHight;
        player = GameObject.Find("PlayerController");
    }

    private void LateUpdate()
    {
        // 确认摄像机目前状态
        HandleCameraState();
        // 摄像机旋转
        HandleRotate();
        // 摄像机位置
        HandlePosition();
        //处理交互
        //跳跃和攀爬时不能交互
        HandlePlayerInteract();
        
    }

    private void HandleCameraState()
    {
        preState = currState;
        currState = PlayerData.MovementData.PlayerState;
        if (currState == PlayerState.StandingUp)
        {
            isStandingUp = true;
        }
        else
        {
            isStandingUp = false;
        }

        if(currState == PlayerState.SqautingDown)
        {
            isSqautingDown = true;
        }
        else
        {
            isSqautingDown = false;
        }

        if(currState == PlayerState.Sliding)
        {
            isSliding = true;
        } 
        else
        {
            isSliding = false;
        }

        if(currState == PlayerState.Jumping)
        {
            if(preState == PlayerState.Sliding)
            {
                isSlidingJump = true;
            }
        }

        if(currState == PlayerState.Vaulting)
        {
            isVaulting = true;
            if (CameraData.Data.State == CameraState.SynchronizeWithPlayer)
                CameraData.Data.State = CameraState.Locked;
        }
        else
        {
            isVaulting = false;
            if (preState == PlayerState.Vaulting)
            {
                isEndVaulting = true;
                if (CameraData.Data.State == CameraState.Locked)
                    CameraData.Data.State = CameraState.SynchronizeWithPlayer;
            }
        }

        if(currState == PlayerState.Grabbing)
        {
            isGrabbing = true;
            if(CameraData.Data.State == CameraState.SynchronizeWithPlayer)
                CameraData.Data.State = CameraState.Locked;
        }
        else
        {
            isGrabbing = false;
            if (preState == PlayerState.Grabbing)
            {
                isEndGrabbing = true;
                if (CameraData.Data.State == CameraState.Locked)
                    CameraData.Data.State = CameraState.SynchronizeWithPlayer;
            }
        }
    }

    // 处理摄像机旋转
    private void HandleRotate()
    {
        Vector3 rotation = Vector3.zero;
        float mouseSensitivity = PlayerData.SettingData.GetMouseSensitivity();
        // 绕自身 Y 轴
        rotation.y = this.transform.eulerAngles.y;
        if (CameraData.Data.State == CameraState.SynchronizeWithPlayer)
        {
            rotation.y += Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        }
        // 绕自身 X 轴
        rotation.x = this.transform.eulerAngles.x;
        if (rotation.x > 180f) rotation.x -= 360f;
        rotation.x -= Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        rotation.x = Mathf.Clamp(rotation.x, CameraData.Data.MinAngle, CameraData.Data.MaxAngle);
        this.transform.rotation = Quaternion.Euler(rotation.x, rotation.y, 0f);
    }

    // 处理摄像机的位置
    private void HandlePosition()
    {
        // 改变目标高度
        if(isSqautingDown || isSliding)
        {
            targetHeight = CameraData.Data.SqautingCameraHight;
        }
        else if (isVaulting || isGrabbing)
        {
            targetHeight = CameraData.Data.VaultingCameraHight;
        }
        else 
        {
            targetHeight = CameraData.Data.StandingCameraHight;
        }

        // 插值运算 y 轴的坐标位置
        Vector3 position = Vector3.zero;
        position.x = player.transform.position.x;
        position.z = player.transform.position.z;
        // 下蹲与翻越完成后的平滑摄像机移动
        if((isSqautingDown || isStandingUp || isEndVaulting || isEndGrabbing) && (Mathf.Abs(this.transform.position.y - (player.transform.position.y + targetHeight)) > 0.001f))
        {
            position.y = Mathf.Lerp(this.transform.position.y, player.transform.position.y + targetHeight, 10f * Time.deltaTime);
        }
        // 滑铲的平滑摄像机移动
        else if((isSliding || isSlidingJump) && (Mathf.Abs(this.transform.position.y - (player.transform.position.y + targetHeight)) > 0.001f))
        {
            position.y = Mathf.Lerp(this.transform.position.y, player.transform.position.y + targetHeight, 15f * Time.deltaTime);
        }
        else
        {
            position.y = player.transform.position.y + targetHeight;
        }

        if(Mathf.Abs(this.transform.position.y - (player.transform.position.y + targetHeight)) < 0.001f)
        {
            isSlidingJump = false;
            isEndVaulting = false;
            isEndGrabbing = false;
        }
        this.transform.position = position;
    }
    // 检查容器的 Tag 和 Layer 是否都是 Container
    private bool CheckContainerTagAndLayer(GameObject interactableObject, GameObject hitObject)
    {
        int containerLayer = LayerMask.NameToLayer("Container");

        if (containerLayer == -1)
        {
            Debug.LogWarning("项目中还没有创建名为 Container 的 Layer");
            return false;
        }

        bool tagFit = interactableObject.CompareTag("Container") || hitObject.CompareTag("Container");
        bool layerFit = interactableObject.layer == containerLayer || hitObject.layer == containerLayer;

        return tagFit && layerFit;
    }
    // 处理玩家交互
    private void HandlePlayerInteract()
    {
        // 没有按下交互键，直接返回
        if (!Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Interact"))))
        {
            return;
        }

        if (Camera.main == null)
        {
            Debug.LogWarning("没有找到 Main Camera，无法进行交互检测");
            return;
        }

        Ray ray = new Ray(Camera.main.transform.position, Camera.main    .transform.forward);

        if (CameraData.Data.DebugInteractRay)
        {
            Debug.DrawRay(ray.origin, ray.direction * PlayerData.MovementData.InteractDistance, Color.red, 1f);
        }

        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, PlayerData.MovementData.InteractDistance))
        {
            return;
        }

        // 从命中的 collider 往父物体查找可交互组件
        InteractableBase interactable = hit.collider.GetComponentInParent<InteractableBase>();

        if (interactable == null)
        {
            return;
        }

        // 如果是容器，额外要求 Tag 和 Layer 都是 Container
        if (interactable is ContainerInteractable)
        {
            if (!CheckContainerTagAndLayer(interactable.gameObject, hit.collider.gameObject))
            {
                Debug.LogWarning("该容器没有同时设置 Tag 和 Layer 为 Container，无法交互");
                return;
            }
        }

        interactable.Interact(this.gameObject);
    }

}
