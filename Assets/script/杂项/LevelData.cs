using System;
using UnityEngine;
using UnityEngine.Playables;
[Serializable]
public class LevelData
{

    public string levelName;                     // 关卡名称（可选，方便在Inspector中识别）
    public GameObject[] objectsToActivate;       // 本关卡需要激活的物体
    public GameObject[] objectsToDeactivate;     // 本关卡需要隐藏的物体
    public Transform spawnPoint;                 // 本关卡的玩家出生点
    public PlayableDirector CutsceneDirector;    // 本关卡动画播放器
}