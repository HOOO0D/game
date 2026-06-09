using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static System.Runtime.CompilerServices.RuntimeHelpers;

public class PlayerSettingData
{
    // 自定义按键的映射表
    private Dictionary<string, string> defaultKeyCodeDictionary = new Dictionary<string, string>()
    {
        // 移动按键
        {"Forward", "W"},
        {"Backward", "S"},
        {"Left", "A"},
        {"Right", "D"},
        // 辅助按键1（跳跃/翻越）
        {"Auxiliary_Button_1", "Space"},
        // 辅助按键2（奔跑/攀爬）
        {"Auxiliary_Button_2", "LeftShift"},
        // 下蹲/滑铲按键
        {"Sqaut", "C"},
        // 武器栏1234
        {"Weapon1", "Alpha1"},
        {"Weapon2", "Alpha2"},
        {"Weapon3", "Alpha3"},
        {"Weapon4", "Alpha4"},
        // 换弹
        {"ReLoad", "R" },
        // 交互
        {"Interact","F" }
    };
    private Dictionary<string, string> currentKeyCodeDictionary = new Dictionary<string, string>();

    // 通知按键映射表发生变化的事件(即已保存）
    private event UnityAction<string> keyCodeDictionaryChange;

    // 添加映射表发生变化的事件监听器
    public void AddKeyCodeDictionaryChangeListener(UnityAction<string> func)
    {
        keyCodeDictionaryChange += func;
    }
    // 去除映射表发生变化的事件监听器
    public void RemoveKeyCodeDictionaryChangeListener(UnityAction<string> func)
    {
        keyCodeDictionaryChange -= func;
    }

    // 加载映射表
    private void loadKeyCodeDictionary()
    {
        foreach (var keyCodeElement in defaultKeyCodeDictionary)
        {
            string action = keyCodeElement.Key;
            string defaultKeyCode = keyCodeElement.Value;
            currentKeyCodeDictionary[action] = PlayerPrefs.GetString(action, defaultKeyCode);
        }
    }

    // 保存映射表
    private void saveKeyCodeDictionary(string[] Action, string[] CurrentKeyCode)
    {
        for (int i = 0; i < Action.Length; i++)
        {
            string action = Action[i];
            string currentKeyCode = CurrentKeyCode[i];
            PlayerPrefs.SetString(action, currentKeyCode);
        }
        PlayerPrefs.Save();
    }
    private void saveKeyCodeDictionary(string action, string currentKeyCode)
    {
        PlayerPrefs.SetString(action, currentKeyCode);
        PlayerPrefs.Save();
    }

    // 获取按键
    public string GetKeyCode(string action)
    {
        return currentKeyCodeDictionary[action];
    }

    // 修改按键
    public void SetKeyCode(string[] Action, string[] KeyCode) 
    {
        for(int i = 0;i < Action.Length; i++)
        {
            string action = Action[i];
            currentKeyCodeDictionary[action] = KeyCode[i];
        }
        saveKeyCodeDictionary(Action, KeyCode);
        keyCodeDictionaryChange?.Invoke("successful saved");
    }
    public void SetKeyCode(string action, string keyCode)
    {
        currentKeyCodeDictionary[action] = keyCode;
        keyCodeDictionaryChange?.Invoke("successful saved");
    }

    // 鼠标灵敏度
    private float defaultMouseSensitivity = 200f;
    private float currentMouseSensitivity;

    // 加载鼠标灵敏度
    private void loadMouseSensitivity()
    {
        currentMouseSensitivity = PlayerPrefs.GetFloat("Mouse_Sensitivity", defaultMouseSensitivity);
    }

    // 保存鼠标灵敏度
    private void saveMouseSensitivity(float sensitivity)
    {
        PlayerPrefs.SetFloat("Mouse_Sensitivity", sensitivity);
        PlayerPrefs.Save();
    }

    // 获取鼠标灵敏度
    public float GetMouseSensitivity()
    {
        return currentMouseSensitivity;
    }

    // 设置鼠标灵敏度
    public void SetMouseSensitivity(float sensitivity)
    {
        currentMouseSensitivity = sensitivity;
        saveMouseSensitivity(sensitivity);
    }

    // 构造函数
    public PlayerSettingData()
    {
        loadKeyCodeDictionary();
        loadMouseSensitivity();
    }
}
