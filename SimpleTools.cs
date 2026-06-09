using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class SimpleTools
{
    // 字符串转 KeyCode
    public static KeyCode String2KeyCode(string source)
    {
        if (System.Enum.TryParse(source, true, out KeyCode result))
        {
            return result;
        }
        else 
        {
            Debug.Log(source + "无法转换");
            return KeyCode.None; 
        }
    }
}
