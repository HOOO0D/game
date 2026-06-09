using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public enum PlayerState
{
    Idle = 0,
    Walking = 1,
    Running = 2,
    Jumping = 3,
    Falling = 4,
    SqautingDown = 5,
    StandingUp = 6,
    Sliding = 7,
    Vaulting = 8,
    Grabbing = 9
}

public class PlayerMovementData
{
    // 行走,奔跑,下蹲时的速度大小
    private float walkSpeed;
    public float WalkSpeed
    {
        get { return walkSpeed; } 
    }
    private float runSpeed;
    public float RunSpeed
    {
        get { return runSpeed; }
    }
    private float sqautSpeed;
    public float SqautSpeed
    {
        get { return sqautSpeed; }
    }
    private float slideSpeed;
    public float SlideSpeed
    {
        get { return slideSpeed; }
    }

    // 站立，下蹲时的人物高度
    private float standHeight;
    public float StandHeight
    {
        get { return standHeight; }
    }
    private float sqautHeight;
    public float SquatHeight
    {
        get { return sqautHeight; }
    }

    // 站立，下蹲时的 controller 的 center
    private Vector3 standCenter;
    public Vector3 StandCenter
    {
        get { return standCenter; }
    }
    private Vector3 sqautCenter;
    public Vector3 SquatCenter
    {
        get { return sqautCenter; }
    }

    // 跳跃高度
    private float jumpHeight;
    public float JumpHeight
    {
        get { return jumpHeight; }
    }

    // 重力
    private float gravity;
    public float Gravity
    {
        get { return gravity; }
    }

    // 最大可翻越高度与最小可翻越高度
    private float maxVaultHeight;
    public float MaxVaultHeight
    {
        get { return maxVaultHeight; }
    }
    private float minVaultHeight;
    public float MinVaultHeight
    {
        get { return minVaultHeight; }
    }

    // 可翻越墙体最大厚度
    private float maxVaultWidth;
    public float MaxVaultWidth
    {
        get { return maxVaultWidth; }
    }

    // 翻越时可挤过去的窗口大小
    private float minVaultWindowHeight;
    public float MinVaultWindowHeight
    {
        get { return minVaultWindowHeight; }
    }

    // 翻越时间
    private float timeToVault;
    public float TimeToVault
    {
        get { return timeToVault; }
    }

    // 最大攀爬高度和最小攀爬高度
    private float maxGrabHeight;
    public float MaxGrabHeight
    {
        get { return maxGrabHeight; }
    }
    private float minGrabHeight;
    public float MinGrabHeight
    {
        get { return minGrabHeight; }
    }

    // 攀爬时间
    private float timeToGrab;
    public float TimeToGrab
    {
        get { return timeToGrab; }
    }

    // 角色状态
    private PlayerState playerState;
    public PlayerState PlayerState
    {
        get { return playerState; }
        set { playerState = value; }
    }

    // 当前速度
    private Vector3 velocity;
    public Vector3 Velocity 
    { 
        get { return velocity; }
        set { velocity = value; }
    }

    // 当前位置
    private Vector3 position;
    public Vector3 Position
    {
        get { return position; }
        set { position = value; }
    }
    //交互距离
    private float interactDistance;
    public float InteractDistance
    {
        get { return interactDistance; }
        set { interactDistance = value; }
    }
    

    // 构造函数中给予默认值
    public PlayerMovementData()
    {
        walkSpeed = 1.8f;
        runSpeed = 4.5f;
        sqautSpeed = 1.5f;
        slideSpeed = 6f;
        standHeight = 1.8f;
        sqautHeight = 0.9f;
        jumpHeight = 0.7f;
        standCenter = Vector3.zero;
        standCenter.y = 0.9f;
        sqautCenter = Vector3.zero;
        sqautCenter.y = 0.45f;
        gravity = 9.8f;
        maxVaultHeight = 1.5f;
        minVaultHeight = 0.9f;
        maxVaultWidth = 0.5f;
        minVaultWindowHeight = 0.8f;
        maxGrabHeight = 2.4f;
        minGrabHeight = 0.9f;
        timeToGrab = 0.5f;
        timeToVault = 1f;
        playerState = PlayerState.Idle;
        velocity = Vector3.zero;
        position = Vector3.zero;
        interactDistance = 2.5f;
    }
}
