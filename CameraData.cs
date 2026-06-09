using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements.Experimental;

public enum CameraState
{
    // 这个指的是第一人称的始终与角色同步
    SynchronizeWithPlayer = 0,
    // 这个指的是锁定视角，不旋转
    Locked = 1
}

public class CameraData
{
    // 相机状态
    private CameraState state;
    public CameraState State
    {
        get { return state; }
        set { state = value; }
    }

    // 相机高度（站姿与蹲姿还有攀爬翻越时的）
    private float standingCameraHeight;
    public float StandingCameraHight
    {
        get { return standingCameraHeight; }
    }
    private float sqautingCameraHeight;
    public float SqautingCameraHight
    {
        get { return sqautingCameraHeight; }
    }
    private float vaultingCameraHeight;
    public float VaultingCameraHight
    {
        get { return vaultingCameraHeight; }
    }

    // 相机向下看和向上看的最大角度
    private float maxAngle;
    public float MaxAngle
    {
        get { return maxAngle; }
    }
    private float minAngle;
    public float MinAngle
    {
        get { return minAngle; }
    }

    private static CameraData data;
    public static CameraData Data
    {
        get
        {
            if (data == null)
            {
                data = new CameraData();
            }
            return data;
        }
    }

    private bool debugInteractRay;
    public bool DebugInteractRay
    {
        get { return debugInteractRay; }
        set { debugInteractRay = value; }
    }
    private CameraData()
    {
        state = CameraState.SynchronizeWithPlayer;
        standingCameraHeight = 1.7f;
        sqautingCameraHeight = 0.8f;
        vaultingCameraHeight = 0.6f;
        maxAngle = 75f;
        minAngle = -75f;
        //显示交互射线调试
        debugInteractRay = false;
}
}
