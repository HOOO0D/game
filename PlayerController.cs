using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using static UnityEditor.FilePathAttribute;
using static UnityEngine.UI.Image;

public class PlayerController : MonoBehaviour
{
    //移动方向
    Vector3 moveDirection;

    //自身的CharacterController和改变其时的目标参数
    private CharacterController controller;
    private float targetHeight;
    private Vector3 targetCentor;

    //是否处于正在蹲下状态和正在站起状态
    private bool isSqautingDown;
    private bool isStandingUp;

    //判断是否处于滑铲状态 与 已处于滑铲状态的时间 以及 滑铲是否被跳跃打断 和 判断当前是否处于滑铲跳状态 还有 滑铲的方向 接下来 滑铲跳时的速度大小
    private bool isSliding;
    private float hasSlidedTime;
    private bool jumpBreakSlide;
    private bool isSlidingJump;
    private Vector3 slidingDirection;
    private float slidingJumpSpeed;

    //翻越和攀爬时的射线检测间隔 与 上一次检测的间隔时间 
    private float timeBetweenVaultCheck;
    private float timeAfterPastVaultCheck;

    //是否处于翻越状态, 已经翻越了的时间，墙体能不能翻越，墙体的宽度
    private bool isVaulting;
    private float hasVaultedTime;
    private bool canVault;
    private float wallWidth;

    //翻越的开始点，最高点，结束点
    private Vector3 beginVaultPoint;
    private Vector3 highestVaultPoint;
    private Vector3 endVaultPoint;

    //是否处于攀爬状态，已经攀爬了的时间，墙体能不能攀爬，攀爬之后是否为蹲姿
    private bool isGrabbing;
    private float hasGrabbedTime;
    private bool canGrab;
    private bool isSquatingAfterGrab;


    //攀爬的开始点，攀爬的结束点
    private Vector3 beginGrabPoint;
    private Vector3 endGrabPoint;

    //射线与墙的接触点
    private Vector3 topOfWallpoint;

    //主摄像机
    private Camera mainCamera;

    //CharacterController的CollisionFlag
    CollisionFlags flags;

    //订阅的事件，玩家状态更新
    private static UnityAction<PlayerState, PlayerState> playerStateChange;
    public static void AddPlayerStateChangeListener(UnityAction<PlayerState, PlayerState> func)
    {
        playerStateChange += func;
    }
    public static void RemovePlayerStateChangeListener(UnityAction<PlayerState, PlayerState> func)
    {
        playerStateChange -= func;
    }
    //移动方向更新
    private static UnityAction<Vector2> playerMoveDirectionChange;
    public static void AddPlayerMoveDirectionChangeListener(UnityAction<Vector2> func)
    {
        playerMoveDirectionChange += func;
    }
    public static void RemovePlayerMoveDirectionChangeListener(UnityAction<Vector2> func)
    {
        playerMoveDirectionChange -= func;
    }

    //初始化参数
    private void Start()
    {
        moveDirection = Vector3.zero;
        controller = this.GetComponent<CharacterController>();
        controller.Move(Vector3.zero);
        targetHeight = controller.height;
        targetCentor = controller.center;
        isSqautingDown = false;
        isStandingUp = false;
        isSliding = false;
        hasSlidedTime = 0;
        jumpBreakSlide = false;
        isSlidingJump = false;
        slidingDirection = Vector3.zero;
        slidingJumpSpeed = 0;
        timeBetweenVaultCheck = 0.1f;
        timeAfterPastVaultCheck = 0f;
        isVaulting = false;
        hasVaultedTime = 0;
        canVault = false;
        wallWidth = 0;
        beginVaultPoint = Vector3.zero;
        highestVaultPoint = Vector3.zero;
        endVaultPoint = Vector3.zero;
        isGrabbing = false;
        canGrab = false;
        hasGrabbedTime = 0;
        isSquatingAfterGrab = false;
        beginGrabPoint = Vector3.zero;
        endGrabPoint = Vector3.zero;
        topOfWallpoint = Vector3.zero;
        mainCamera = Camera.main;
        flags = controller.Move(Vector3.zero);
    }

    private void Update()
    {
        //获取上一帧的速度(非攀爬状态下）
        Vector3 velocity = PlayerData.MovementData.Velocity;
        //判断攀爬
        HandlePlayerVault();
        HandlePlayerGrab();
        if (isVaulting || isGrabbing)
        {
            HandlePlayerState(velocity);
            return;
        }
        //旋转与垂直和水平速度计算
        HandlePlayerRotate();
        if (isSliding || isSlidingJump)
        {
            HandlePlayerVerticalMoveSpeedSliding(ref velocity);
            HandlePlayerHorizontalMoveSpeedSliding(ref velocity);
        }
        else
        {
            //确定是否可以翻越或攀爬，每0.1s检测一回
            timeAfterPastVaultCheck += Time.deltaTime;
            if (timeAfterPastVaultCheck >= timeBetweenVaultCheck)
            {
                HandlePlayerForwardCollision();
                timeAfterPastVaultCheck = 0;
            }
            HandlePlayerVerticalMoveSpeed(ref velocity);
            HandlePlayerHorizontalMoveSpeed(ref velocity);
        }
        //移动
        HandlePlayerMove(velocity);
        //CharacterController自身参数的一些改变
        //例如下蹲之后的碰撞体改变
        HandlePlayerCharacterControllerChange(velocity);
        //变更玩家移动状态
        HandlePlayerState(velocity);
    }

    //执行翻越
    private void HandlePlayerVault()
    {
        //按下键之后开始翻越
        if (canVault)
        {
            if (Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_1"))) && !isSqautingDown && !isStandingUp
                && PlayerData.MovementData.PlayerState == PlayerState.Running)
            {
                //记录起始点，最高点，结束点
                //起始点就是当前位置，y轴要加上1.1f，因为翻越的时候相机高度是0.6f
                beginVaultPoint = this.transform.position;
                beginVaultPoint.y += CameraData.Data.StandingCameraHight - CameraData.Data.VaultingCameraHight; //1.7 - 0.6
                //终止点的x，y就是起始点向前走一段距离（这里是两倍半径加上墙的宽度加上些许偏差）y轴大概率就和起始点一致,不一致的情况太少见，毕竟很少会有翻越之后地面距离墙只有0.6f
                endVaultPoint = this.transform.position + this.transform.forward * (2 * controller.radius + wallWidth + 0.1f); //2 * 0.45 + wallWidth + 0.1f(偏差）
                //最高点就是两点之间的x，z和墙顶部的y
                highestVaultPoint = (beginVaultPoint + endVaultPoint) / 2;
                highestVaultPoint.y = topOfWallpoint.y;
                //将isVaulting置为true且将controller暂时失活处理
                isVaulting = true;
                controller.enabled = false;
                canVault = false;
            }
        }

        //翻越时执行的
        if (isVaulting)
        {
            hasVaultedTime += Time.deltaTime;
            float t = Mathf.Clamp01(hasVaultedTime / PlayerData.MovementData.TimeToVault);
            //先确定水平位置
            Vector3 position = Vector3.Lerp(beginVaultPoint, endVaultPoint, t);
            //竖直位置y = y0 + 4h × (t - t^2)
            float h = highestVaultPoint.y - beginVaultPoint.y;
            position.y = beginVaultPoint.y + (4f * h) * (t - t * t);
            this.transform.position = position;
            //翻越完成之后将isVaulting置回并且激活controller
            if (t >= 1f)
            {
                isVaulting = false;
                controller.enabled = true;
                hasVaultedTime = 0f;
            }
        }
    }

    private void HandlePlayerGrab()
    {
        if(canGrab)
        {
            //按下键之后开始攀爬，奔跑，静止，行走，空中均可触发触发攀爬，也就是除了蹲着，其他能让canGrab为true的状态均可以触发攀爬
            if (Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_1"))) && !isSqautingDown && !isStandingUp)
            {
                //记录起始点和终止点
                //起始点就是当前位置，y轴要加上1.1f，因为翻越的时候相机高度是0.6f
                beginGrabPoint = this.transform.position;
                beginGrabPoint.y += CameraData.Data.StandingCameraHight - CameraData.Data.VaultingCameraHight; //1.7 - 0.6
                //最高点就是墙顶部的那个点再加上碰撞体半径的forward（翻越得再深一点防止掉下去）
                endGrabPoint = topOfWallpoint + controller.radius * this.transform.forward;
                //将将isGrabbing置为true且将controller暂时失活处理
                isGrabbing = true;
                controller.enabled = false;
                canGrab = false;
            }
        }

        //攀爬时进行的
        if(isGrabbing)
        {
            hasGrabbedTime += Time.deltaTime;
            float t = Mathf.Clamp01(hasGrabbedTime / PlayerData.MovementData.TimeToGrab);
            //先确定水平位置
            Vector3 position = Vector3.Lerp(beginGrabPoint, endGrabPoint, t);
            //竖直位置y = y0 + h × (2t - t^2)
            float h = endGrabPoint.y - beginGrabPoint.y;
            position.y = beginGrabPoint.y + h * (2f * t - t * t);
            this.transform.position = position;
            //翻越完成之后将isGrabbing置回并且激活controller
            if (t >= 1f)
            {
                isGrabbing = false;
                controller.enabled = true;
                hasGrabbedTime = 0f;
            }
        }
    }

    //在前方发射射线，并确定是否可以翻越或攀爬
    private void HandlePlayerForwardCollision()
    {
        //我们先在CharacterController头顶（玩家高度1.8）的前方0.55（半径+0.1）上方1的位置向下按一定频率发射射线，长度为2f，如果没有碰撞则记为前方没障碍物
        bool hasWall = false;
        Vector3 forwardRaycastOrigin = new Vector3(
            this.transform.position.x + this.transform.forward.x * (controller.radius + 0.1f),
            this.transform.position.y + PlayerData.MovementData.StandHeight + 1f,
            this.transform.position.z + this.transform.forward.z * (controller.radius + 0.1f));
        float forwardRaycastDistance = 3f - PlayerData.MovementData.MinVaultHeight;
        //在墙顶端的碰撞点
        RaycastHit hitPointOfTopOfWall;
        if (Physics.Raycast(forwardRaycastOrigin, Vector3.down, out hitPointOfTopOfWall, forwardRaycastDistance))
        {
            topOfWallpoint = hitPointOfTopOfWall.point;
            string tag = hitPointOfTopOfWall.collider.tag;
            //如果第一条射线碰撞通过，则从碰撞点向上再发射一条射线判断窗口的大小
            if(tag == "Wall" || tag == "WallClimbable")
            {
                hasWall = true;
            }
        }

        //如果前方有墙则先开始检测我们这个墙可不可以被翻越
        if(hasWall)
        {
            //先检测墙体的高度符不符合可翻越的需求
            bool wallHeightFit = false;
            if (topOfWallpoint.y - this.transform.position.y >= PlayerData.MovementData.MinVaultHeight && topOfWallpoint.y - this.transform.position.y <= PlayerData.MovementData.MaxVaultHeight)
            {
                wallHeightFit = true;
            }

            //再检查窗口是否符合大小
            bool windowSizeFit = false;
            if (wallHeightFit)
            {
                Vector3 windowSizeCheckRaycastOrigin = new Vector3(
                    forwardRaycastOrigin.x,
                    hitPointOfTopOfWall.point.y - 0.1f,
                    forwardRaycastOrigin.z);
                float windowSizeCheckRaycastDistance = 1f;
                RaycastHit hitPointOfTopOfWindow;
                //如果碰撞了就说明第一次的碰撞点上方还有障碍物,则确定是否窗口小于预期大小
                if (Physics.Raycast(windowSizeCheckRaycastOrigin, Vector3.up, out hitPointOfTopOfWindow, windowSizeCheckRaycastDistance))
                {
                    if (Vector3.Distance(hitPointOfTopOfWall.point, hitPointOfTopOfWindow.point) >= PlayerData.MovementData.MinVaultWindowHeight)
                    {
                        windowSizeFit = true;
                    }
                }
                //如果没碰撞，则说明这个墙体不是窗口，就可以直接进入下一步判断了
                else
                {
                    windowSizeFit = true;
                }
            }
            
            //再检测墙体的厚度，就是在碰撞点的y轴的下0.05高度从玩家发射正反两条横向的射线确认墙的厚度
            bool wallWidthFit = false;
            if(wallHeightFit && windowSizeFit) 
            {
                Vector3 wallWidthCheckRaycastOrigin_1 = new Vector3(
                this.transform.position.x,
                topOfWallpoint.y - 0.1f,
                this.transform.position.z);
                float wallWidthCheckRaycastDistance_1 = 3 * controller.radius + PlayerData.MovementData.MaxVaultWidth + 0.1f;//这个就是半径+直径+最大可翻越厚度+0.1f
                RaycastHit[] hitsPointOfSideOfWall_1 = Physics.RaycastAll(wallWidthCheckRaycastOrigin_1, this.transform.forward, wallWidthCheckRaycastDistance_1);
                //SideOfWall数组长度为1的时候说明只有一面墙体，长度为2的时候说明空间不足以容纳角色，长度为0的时候说明墙体是悬空状态的（也就是要蹲着过去的那种管道一样的东西）前面检测到的是墙体的内部
                List<Vector3> SideOfWall_1 = new List<Vector3>();
                foreach (RaycastHit hit in hitsPointOfSideOfWall_1)
                {
                    if (hit.collider.CompareTag("Player"))
                    {
                        continue;
                    }
                    if (hit.collider.CompareTag("Wall"))
                    {
                        SideOfWall_1.Add(hit.point);
                        continue;
                    }
                    if (hit.collider.CompareTag("WallClimbable"))
                    {
                        SideOfWall_1.Add(hit.point);
                        continue;
                    }
                }
                //第二条线是从第一条线的尾端反向射出的线，用作识别另一面的碰撞
                Vector3 wallWidthCheckRaycastOrigin_2 = new Vector3(
                    wallWidthCheckRaycastOrigin_1.x + wallWidthCheckRaycastDistance_1 * this.transform.forward.x,
                    wallWidthCheckRaycastOrigin_1.y,
                    wallWidthCheckRaycastOrigin_1.z + wallWidthCheckRaycastDistance_1 * this.transform.forward.z);
                float wallWidthCheckRaycastDistance_2 = wallWidthCheckRaycastDistance_1;
                RaycastHit[] hitsPointOfSideOfWall_2 = Physics.RaycastAll(wallWidthCheckRaycastOrigin_2, -this.transform.forward, wallWidthCheckRaycastDistance_2);
                List<Vector3> SideOfWall_2 = new List<Vector3>();
                foreach (RaycastHit hit in hitsPointOfSideOfWall_2)
                {
                    if (hit.collider.CompareTag("Player"))
                    {
                        continue;
                    }
                    if (hit.collider.CompareTag("Wall"))
                    {
                        SideOfWall_2.Add(hit.point);
                        continue;
                    }
                    if (hit.collider.CompareTag("WallClimbable"))
                    {
                        SideOfWall_2.Add(hit.point);
                        continue;
                    }
                }
                //只有两个数组长度都为1的时候才继续计算
                if (SideOfWall_1.Count == 1 && SideOfWall_2.Count == 1)
                {
                    wallWidth = Vector3.Distance(SideOfWall_1[0], SideOfWall_2[0]);
                    if (wallWidth <= PlayerData.MovementData.MaxVaultWidth)
                    {
                        wallWidthFit = true;
                    }
                }
            }

            //最后确定头顶有没有碰撞
            bool isNothingBelow = false;
            if (wallWidthFit && windowSizeFit && wallHeightFit)
            {
                //检测的距离为：墙高度+窗口大小最小高度-射线（球体）碰撞体半径
                float distance = topOfWallpoint.y - this.transform.position.y + PlayerData.MovementData.MinVaultWindowHeight - 0.4f;
                float radius = 0.4f;
                if (!Physics.SphereCast(this.transform.position, radius, Vector3.up, out RaycastHit hit, distance))
                {
                    isNothingBelow = true;
                }
            }

            //四个条件满足即可翻越
            if (wallWidthFit && windowSizeFit && wallHeightFit && isNothingBelow)
            {
                canVault = true;
            }
            else
            {
                canVault = false;
            }
        }
        //Debug.Log(canVault);

        //判断能不能攀爬
        if (hasWall)
        {
            //先检测墙体的高度符不符合可攀爬的需求
            bool wallHeightFit = false;
            if (topOfWallpoint.y - this.transform.position.y >= PlayerData.MovementData.MinGrabHeight && topOfWallpoint.y - this.transform.position.y <= PlayerData.MovementData.MaxGrabHeight)
            {
                wallHeightFit = true;
            }

            //再检测窗口（这里应该可以类比成管道）大小能不能容纳下我们的身躯（最小向左0.5向右0.5，即半径，这里考虑到皮肤厚度和误差把这个值设为0.55，高1.1，即蹲伏状态的高度+0.1）
            bool windowSizeFit = false;
            if (wallHeightFit)
            {
                //先检测窗口高度，向上发射射线
                Vector3 windowSizeCheckRaycastOrigin_1 = new Vector3(
                    forwardRaycastOrigin.x,
                    hitPointOfTopOfWall.point.y - 0.1f,
                    forwardRaycastOrigin.z);
                float windowSizeCheckRaycastDistance_1 = PlayerData.MovementData.StandHeight + 0.2f;//站姿高度+0.1+0.1，后面那个0.1是因为我们使这个点在hitPointOfTopOfWall.point.y - 0.1f的位置发射
                RaycastHit hitPointOfTopOfWindow;
                //如果碰撞了就说明第一次的碰撞点上方还有障碍物,则确定是否窗口小于预期大小(蹲姿高度+0.1f)
                if (Physics.Raycast(windowSizeCheckRaycastOrigin_1, Vector3.up, out hitPointOfTopOfWindow, windowSizeCheckRaycastDistance_1))
                {
                    if (Vector3.Distance(hitPointOfTopOfWall.point, hitPointOfTopOfWindow.point) > PlayerData.MovementData.SquatHeight + 0.1f)
                    {
                        //有碰撞就证明大概率站不起来
                        isSquatingAfterGrab = true;
                        //向左发射的射线
                        Vector3 windowSizeCheckRaycastOrigin_2 = new Vector3(
                            forwardRaycastOrigin.x,
                            hitPointOfTopOfWall.point.y + 0.1f,
                            forwardRaycastOrigin.z);
                        float windowSizeCheckRaycastDistance_2 = controller.radius + 0.05f;
                        //向右发射的射线
                        Vector3 windowSizeCheckRaycastOrigin_3 = new Vector3(
                            forwardRaycastOrigin.x,
                            hitPointOfTopOfWall.point.y + 0.1f,
                            forwardRaycastOrigin.z);
                        float windowSizeCheckRaycastDistance_3 = controller.radius + 0.05f;
                        //最后确定窗口宽度是否适合
                        if(!Physics.Raycast(windowSizeCheckRaycastOrigin_2, -this.transform.right, windowSizeCheckRaycastDistance_2)
                            && !Physics.Raycast(windowSizeCheckRaycastOrigin_3, this.transform.right, windowSizeCheckRaycastDistance_3))
                        {
                            windowSizeFit = true;
                        }
                    }
                }
                //如果没碰撞，则说明这个墙体不是窗口或者高度完全可以容纳下站立着的我们，则只需判断宽度是否符合
                else
                {
                    isSquatingAfterGrab = false;
                    //向左发射的射线
                    Vector3 windowSizeCheckRaycastOrigin_2 = new Vector3(
                        forwardRaycastOrigin.x,
                        hitPointOfTopOfWall.point.y + 0.1f,
                        forwardRaycastOrigin.z);
                    float windowSizeCheckRaycastDistance_2 = controller.radius + 0.05f;
                    //向右发射的射线
                    Vector3 windowSizeCheckRaycastOrigin_3 = new Vector3(
                        forwardRaycastOrigin.x,
                        hitPointOfTopOfWall.point.y + 0.1f,
                        forwardRaycastOrigin.z);
                    float windowSizeCheckRaycastDistance_3 = controller.radius + 0.05f;
                    //最后确定窗口宽度是否适合
                    if (!Physics.Raycast(windowSizeCheckRaycastOrigin_2, -this.transform.right, windowSizeCheckRaycastDistance_2)
                        && !Physics.Raycast(windowSizeCheckRaycastOrigin_3, this.transform.right, windowSizeCheckRaycastDistance_3))
                    {
                        windowSizeFit = true;
                    }
                }
            }

            //最后确定头顶有没有碰撞
            bool isNothingBelow = false;
            if(windowSizeFit && wallHeightFit)
            {
                //检测的距离为：墙高度+窗口大小最小高度-射线（球体）碰撞体半径
                float distance = topOfWallpoint.y - this.transform.position.y + PlayerData.MovementData.SquatHeight + 0.1f - 0.4f;
                float radius = 0.4f;
                if(!Physics.SphereCast(this.transform.position, radius, Vector3.up, out RaycastHit hit, distance))
                {
                    isNothingBelow = true;
                }
            }

            //满足上述条件即能攀爬
            if(windowSizeFit && wallHeightFit && isNothingBelow)
            {
                canGrab = true;
            }
            else
            {
                canGrab = false;
            }
        }
        //Debug.Log(canGrab);

        //翻越优先级高于攀爬
        if (canGrab && canVault)
        {
            canGrab = false;
        }

        //如果前方没墙则将这俩全都置回false
        if (!hasWall && (canVault || canGrab))
        {
            canVault = false;
            canGrab = false;
        }
    }

    //CharacterController自身参数的一些改变
    private void HandlePlayerCharacterControllerChange(Vector3 velocity)
    {
        //行走,静止不动都可以进入蹲伏状态
        if ((PlayerData.MovementData.PlayerState == PlayerState.Idle || PlayerData.MovementData.PlayerState == PlayerState.Walking ) 
            && Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Sqaut")))) 
        {
            isSqautingDown = true;
            targetHeight = PlayerData.MovementData.SquatHeight;
            targetCentor = PlayerData.MovementData.SquatCenter;
        }

        //如果滑铲状态被触发则改变目标高度，准备滑铲时侧面不能碰到东西
        if(PlayerData.MovementData.PlayerState == PlayerState.Running && Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Sqaut")))
            && ((flags & CollisionFlags.Sides) == 0))
        {
            //按下的瞬间记录滑铲的速度
            slidingDirection.x = velocity.x;
            slidingDirection.z = velocity.z;
            slidingDirection = slidingDirection.normalized;
            //将isSliding置为true
            isSliding = true;
            targetHeight = PlayerData.MovementData.SquatHeight;
            targetCentor = PlayerData.MovementData.SquatCenter;
        }

        //蹲伏状态恢复
        if(PlayerData.MovementData.PlayerState == PlayerState.SqautingDown && Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Sqaut")))
            || PlayerData.MovementData.PlayerState == PlayerState.SqautingDown && Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_1"))))
        {
            //从脚底发射一条长度为1.61f的球体检测碰撞,头上有东西就不站起来
            float distance = 1.61f;
            float radius = 0.4f;
            if (Physics.SphereCast(this.transform.position, radius, Vector3.up, out RaycastHit hit, distance))
            {
                return;
            }
            isSqautingDown = false;
            isStandingUp = true;
            targetHeight = PlayerData.MovementData.StandHeight;
            targetCentor = PlayerData.MovementData.StandCenter;
        }

        //滑铲状态被跳跃打断（jumpBreakSlide是在速度计算中被置true的，第二个判断条件由于state还未更改，所以在jumpBreakSlide置true这一帧的现在state还是Sliding，这是为了使该代码只执行一次，jumpBreakSlide在后续的几帧仍为真）
        if (jumpBreakSlide && PlayerData.MovementData.PlayerState == PlayerState.Sliding)
        {
            //从脚底发射一条长度为1.61f的球体检测碰撞,头上有东西就不跳起来
            float distance = 1.61f;
            float radius = 0.4f;
            if (Physics.SphereCast(this.transform.position, radius, Vector3.up, out RaycastHit hit, distance))
            {
                return;
            }
            isSliding = false;
            isSlidingJump = true;
            targetHeight = PlayerData.MovementData.StandHeight;
            targetCentor = PlayerData.MovementData.StandCenter;
        }

        //如果滑铲状态被碰撞中断，即在isSliding和isSlidingJump都为false但state还未更改的时候要将targetHeight和targetCenter重新设置一下, 让其自动站立
        if (!isSliding && !isSlidingJump && PlayerData.MovementData.PlayerState == PlayerState.Sliding) 
        {
            //从脚底发射一条长度为1.61f的球体检测碰撞,头上有东西就不站起来
            float distance = 1.61f;
            float radius = 0.4f;
            if (Physics.SphereCast(this.transform.position, radius, Vector3.up, out RaycastHit hit, distance))
            {
                isSqautingDown = true;
                targetHeight = PlayerData.MovementData.SquatHeight;
                targetCentor = PlayerData.MovementData.SquatCenter;
                return;
            }
            //不然就站起来
            isStandingUp = true;
            targetHeight = PlayerData.MovementData.StandHeight;
            targetCentor = PlayerData.MovementData.StandCenter;
        }

        //攀爬之后如果需要蹲则直接把controller的参数改掉
        if (!isGrabbing && PlayerData.MovementData.PlayerState == PlayerState.Grabbing && isSquatingAfterGrab)
        {
            isSqautingDown = true;
            targetCentor = PlayerData.MovementData.SquatCenter;
            targetHeight = PlayerData.MovementData.SquatHeight;
            controller.height = PlayerData.MovementData.SquatHeight;
            controller.center = PlayerData.MovementData.SquatCenter;
        }

        //平滑过渡处于蹲下的状态的时候是要平滑处理controller高度和中心的
        if (Mathf.Abs(controller.height - targetHeight) > 0.01f && 
            (PlayerData.MovementData.PlayerState == PlayerState.SqautingDown || PlayerData.MovementData.PlayerState == PlayerState.StandingUp))
        {
            controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * 10f);
        }
        if((controller.center - targetCentor).magnitude > 0.01f && 
            (PlayerData.MovementData.PlayerState == PlayerState.SqautingDown || PlayerData.MovementData.PlayerState == PlayerState.StandingUp))
        {
            controller.center = Vector3.Lerp(controller.center, targetCentor, Time.deltaTime * 10f);
        }
        //如果说抵达目标站立高度，目标高度满足则中心也会满足，所以这里只用作一个的比较，如果处于蹲姿则将蹲姿状态退出
        if(Mathf.Abs(controller.height - PlayerData.MovementData.StandHeight) < 0.01f && PlayerData.MovementData.PlayerState == PlayerState.StandingUp) 
        {
            isStandingUp = false;
        }

        //滑铲时的平滑变化应当更加迅捷
        if(Mathf.Abs(controller.height - targetHeight) > 0.01f &&
            (PlayerData.MovementData.PlayerState == PlayerState.Sliding || jumpBreakSlide))
        {
            controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * 15f);
        }
        if((controller.center - targetCentor).magnitude > 0.01f &&
            (PlayerData.MovementData.PlayerState == PlayerState.Sliding || jumpBreakSlide))
        {
            controller.center = Vector3.Lerp(controller.center, targetCentor, Time.deltaTime * 15f);
        }
        //如果抵达目标站立高度，则将jumpBreakSlide置回false
        if (Mathf.Abs(controller.height - PlayerData.MovementData.StandHeight) < 0.01f && jumpBreakSlide)
        {
            jumpBreakSlide = false;
        }
    }

    //旋转方向处理
    private void HandlePlayerRotate()
    {
        //只绕y轴转
        Vector3 rotation = Vector3.zero;
        rotation.y = this.transform.eulerAngles.y;
        float mouseSensitivity = PlayerData.SettingData.GetMouseSensitivity();
        float rotationY = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        rotation.y += rotationY;
        this.transform.rotation = Quaternion.Euler(0f, rotation.y, 0f);
    }

    //滑铲时竖直速度
    private void HandlePlayerVerticalMoveSpeedSliding(ref Vector3 velocity)
    {
        //已经滑铲了的时间累加
        if(!isSlidingJump)
            hasSlidedTime += Time.deltaTime;

        //滑铲跳判断，按下键且处于地面，且处于滑铲状态，且距离按下滑铲的那一瞬间已经过去了0.5s，就给予其和跳跃一致的速度
        if (Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_1"))) && controller.isGrounded 
            && isSliding && hasSlidedTime >= 0.5f)
        {
            //从头顶发射一条长度为1.01f的射线检测碰撞,头上有东西就不跳
            float distance = 1.01f;
            Vector3 height = Vector3.zero;
            height.y = PlayerData.MovementData.SquatHeight;
            if (Physics.Raycast(this.transform.position + height, Vector3.up, distance))
            {
                return;
            }
            //v = 根号下2gh
            velocity.y = Mathf.Sqrt(PlayerData.MovementData.JumpHeight * 2f * PlayerData.MovementData.Gravity);
            jumpBreakSlide = true;
            hasSlidedTime = 0;
            return;
        }

        //头顶碰撞天花板时要将垂直速度设为0
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0)
        {
            velocity.y = 0;
        }

        //重力对其的影响
        if (!controller.isGrounded)
        {
            velocity.y -= PlayerData.MovementData.Gravity * Time.deltaTime;
            return;
        }

        //滑铲跳落地的那一刻退出滑铲跳状态
        if(controller.isGrounded && isSlidingJump)
        {
            isSlidingJump = false;
            return;
        }
    }

    //处理竖直上的速度
    private void HandlePlayerVerticalMoveSpeed(ref Vector3 velocity)
    {
        //跳跃判断
        if (Input.GetKeyDown(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_1"))) && controller.isGrounded && !isSqautingDown && !isStandingUp)
        {
            //v = 根号下2gh
            velocity.y = Mathf.Sqrt(PlayerData.MovementData.JumpHeight * 2f * PlayerData.MovementData.Gravity);
            return;
        }

        //头顶碰撞天花板时要将垂直速度设为0
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0)
        {
            velocity.y = 0;
        }

        //重力对其的影响
        if (!controller.isGrounded)
        {
            velocity.y -= PlayerData.MovementData.Gravity * Time.deltaTime;
            return;
        }
    }

    //滑铲时水平速度
    private void HandlePlayerHorizontalMoveSpeedSliding(ref Vector3 velocity)
    {
        //如果滑铲或者滑铲跳的时候发生侧面的碰撞就退出滑铲或滑铲跳状态，且执行默认水平速度计算
        if((flags & CollisionFlags.Sides) != 0)
        {
            isSliding = false;
            isSlidingJump = false;
            HandlePlayerHorizontalMoveSpeed(ref velocity);
            return;
        }

        //计算滑铲时的实际移动速度（速率大小），未跳跃前的速度会在0.3s时升到最高，0.8s到2s时逐渐降到0，滑铲跳在空中的速度是保持不变的
        float moveSpeed = 0;
        if(isSliding)
        {
            if(hasSlidedTime <= 0.3f)
            {
                moveSpeed = (PlayerData.MovementData.SlideSpeed - PlayerData.MovementData.RunSpeed) * hasSlidedTime / 0.3f + PlayerData.MovementData.RunSpeed;
            }
            else if(hasSlidedTime <= 0.8f)
            {
                moveSpeed = PlayerData.MovementData.SlideSpeed;
            }
            else if(hasSlidedTime <= 2f)
            {
                moveSpeed = PlayerData.MovementData.SlideSpeed * (1 - (hasSlidedTime - 0.8f) / 1.2f);
            }
            else
            {
                moveSpeed = 0;
                hasSlidedTime = 0;
                isSliding = false;
            }

            //最后将滑铲跳时的速度同步一下
            slidingJumpSpeed = moveSpeed;
        }

        //滑铲跳后的实际移动速度（速率大小）
        if (isSlidingJump)
        {
            moveSpeed = slidingJumpSpeed;
        }

        //计算速度
        velocity.x = slidingDirection.x * moveSpeed;
        velocity.z = slidingDirection.z * moveSpeed;
    }

    //确定水平上的速度
    private void HandlePlayerHorizontalMoveSpeed(ref Vector3 velocity)
    {
        //先计算水平移动方向
        Vector3 preMoveDirection = moveDirection;
        moveDirection = Vector3.zero;

        //这个是我要传出去的变量（玩家相对于自己的移动方向）由于动画机那层有个平滑计算，所以这里我每一帧都要传
        Vector3 moveDirectionSelf = Vector3.zero;
        if (Input.GetKey(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Forward"))))
        {
            moveDirection += this.transform.forward;
            moveDirectionSelf += Vector3.forward;
        }
        if (Input.GetKey(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Backward"))))
        {
            moveDirection -= this.transform.forward;
            moveDirectionSelf -= Vector3.forward;
        }
        if (Input.GetKey(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Right"))))
        {
            moveDirection += this.transform.right;
            moveDirectionSelf += Vector3.right;
        }
        if (Input.GetKey(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Left"))))
        {
            moveDirection -= this.transform.right;
            moveDirectionSelf -= Vector3.right;
        }
        moveDirection = Vector3.Normalize(moveDirection);
        playerMoveDirectionChange?.Invoke(new Vector2(moveDirectionSelf.x, moveDirectionSelf.z));

        //如果水平方向不移动，就直接将水平速度归零
        if(moveDirection.sqrMagnitude ==  0)
        {
            velocity.x = 0;
            velocity.z = 0;
            return;
        }

        //判断奔跑键是否按下，如果按下就按照奔跑的速度移动（排除向后方移动的情况）
        if (Input.GetKey(SimpleTools.String2KeyCode(PlayerData.SettingData.GetKeyCode("Auxiliary_Button_2"))) && Vector3.Dot(moveDirection, this.transform.forward) > 0 
            && !isSqautingDown && !isStandingUp)
        {
            velocity.x = moveDirection.x * PlayerData.MovementData.RunSpeed;
            velocity.z = moveDirection.z * PlayerData.MovementData.RunSpeed;
            return;
        }

        //处于蹲姿减速
        if(isSqautingDown || isStandingUp)
        {
            velocity.x = moveDirection.x * PlayerData.MovementData.SqautSpeed;
            velocity.z = moveDirection.z * PlayerData.MovementData.SqautSpeed;
            return;
        }

        //不然就是处于走姿
        velocity.x = moveDirection.x * PlayerData.MovementData.WalkSpeed;
        velocity.z = moveDirection.z * PlayerData.MovementData.WalkSpeed;
    }

    //最终的移动和参数更新
    private void HandlePlayerMove(Vector3 velocity)
    {
        flags = controller.Move(velocity * Time.deltaTime);

        PlayerData.MovementData.Velocity = velocity;
        PlayerData.MovementData.Position = this.transform.position;
    }

    //玩家状态更新
    private void HandlePlayerState(Vector3 velocity)
    {
        PlayerState preState = PlayerData.MovementData.PlayerState;
        //正在翻越攀爬直接返回
        if(isVaulting)
        {
            PlayerData.MovementData.PlayerState = PlayerState.Vaulting;
            if(preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }

        if(isGrabbing)
        {
            PlayerData.MovementData.PlayerState = PlayerState.Grabbing;
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }

        //是蹲姿直接返回
        if (isSqautingDown)
        {
            PlayerData.MovementData.PlayerState = PlayerState.SqautingDown;
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }

        if (isStandingUp)
        {
            PlayerData.MovementData.PlayerState = PlayerState.StandingUp;
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }

        //正在滑铲直接返回
        if(isSliding)
        {
            PlayerData.MovementData.PlayerState = PlayerState.Sliding;
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }
        
        //如果在浮空状态，则判断y轴速度，向上为jumping，向下为falling
        if (!controller.isGrounded)
        {
            if(velocity.y < 0)
            {
                PlayerData.MovementData.PlayerState = PlayerState.Falling;
            }
            else
            {
                PlayerData.MovementData.PlayerState = PlayerState.Jumping;
            }
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }
        
        //如果不在浮空状态，则有可能是蹲姿，如果不是蹲姿，则根据速度大小判断状态
        if(controller.isGrounded)
        {
            float sqr = velocity.x * velocity.x + velocity.z * velocity.z;
            if (sqr < 0.01f)
            {
                PlayerData.MovementData.PlayerState = PlayerState.Idle;
            }
            if (sqr > 0.01f && sqr < PlayerData.MovementData.WalkSpeed * PlayerData.MovementData.WalkSpeed + 0.01f)
            {
                PlayerData.MovementData.PlayerState = PlayerState.Walking;
            }
            if (sqr > PlayerData.MovementData.WalkSpeed * PlayerData.MovementData.WalkSpeed + 0.01f)
            {
                PlayerData.MovementData.PlayerState = PlayerState.Running;
            }
            if (preState != PlayerData.MovementData.PlayerState)
            {
                playerStateChange?.Invoke(preState, PlayerData.MovementData.PlayerState);
            }
            //Debug.Log(PlayerData.MovementData.PlayerState);
            return;
        }
    }
}
