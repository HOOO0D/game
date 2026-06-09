using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FristPersonCamera : MonoBehaviour
{
    void Start()
    {
        // 隐藏鼠标光标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
