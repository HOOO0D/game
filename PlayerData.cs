using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PlayerData
{
    private static PlayerMovementData movementData;
    public static PlayerMovementData MovementData
    {
        get
        {
            if(movementData == null)
            {
                movementData = new PlayerMovementData();
            }
            return movementData;
        }
    }
    private static PlayerSettingData settingData;
    public static PlayerSettingData SettingData
    {
        get 
        { 
            if(settingData == null)
            {
                settingData = new PlayerSettingData();
            } 
            return settingData;
        }
    }
}
