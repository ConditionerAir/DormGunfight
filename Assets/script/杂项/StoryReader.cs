using UnityEngine;
using System.Collections.Generic;
using TMPro;  // 引入 TextMeshPro 命名空间

public class StoryReader : MonoBehaviour
{
    // TextMeshPro 文本组件
    public TextMeshProUGUI tmpText;

    // 存储从文件中读取的每一行对话
    public List<string> dialogues = new List<string>();
    // 当前播放的对话索引
    public int currentIndex = 0;
    // 剧情播放计时器
    public float timer = 0f;
    // 剧情是否正在播放
    public bool isPlaying = false;
    // 剧情文本名称
    public string dialoguesName;
    void Awake()
    {
        // 获取挂载在同一个 GameObject 上的 TextMeshProUGUI 组件
        tmpText = GetComponent<TextMeshProUGUI>();
    }

    void Start()
    {
        // 启动时加载剧情文件
        LoadStory();
    }

    // 从 StreamingAssets 加载 story.txt
    void LoadStory()
    {

        string filePath = System.IO.Path.Combine(Application.streamingAssetsPath, dialoguesName,".txt");

        if (System.IO.File.Exists(filePath))
        {
            string[] lines = System.IO.File.ReadAllLines(filePath);
            foreach (string line in lines)
            {
                if (!string.IsNullOrEmpty(line))
                    dialogues.Add(line);
            }
        }
        else
        {
            Debug.LogError("找不到剧情文件！路径: " + filePath);
        }
    }

    // 由 Timeline Signal 调用的公开方法，开始播放剧情
    public void StartStory()
    {
        currentIndex = 0;
        timer = 0f;
        isPlaying = true;

        // 如果有对话，立刻显示第一句
        if (dialogues.Count > 0)
            ShowFirstDialogue();
    }

    void Update()
    {

        // 不在播放状态或没有对话时，直接返回
        if (!isPlaying || dialogues.Count == 0) return;

        // 累加时间
        timer += Time.deltaTime;

        // 检查是否还有未播放的对话
        if (currentIndex < dialogues.Count)
        {
            // 将当前行按逗号分割，例如 "3,欢迎来到这个世界"
            string[] parts = dialogues[currentIndex].Split(',');
            float triggerTime = float.Parse(parts[0]); // 获取时间
            string dialogueContent = parts[1];          // 获取对话内容

            // 如果已经到达触发时间
            if (timer >= triggerTime)
            {
                // 显示对话内容
                tmpText.text = dialogueContent;
                // 指向下一句
                currentIndex++;
            }
        }
        else
        {
            // 所有对话播放完毕
            isPlaying = false;
        }
    }

    // 显示第一句对话（在 StartStory 中调用）
    void ShowFirstDialogue()
    {
        string[] parts = dialogues[0].Split(',');
        tmpText.text = parts[1];
        currentIndex = 1; // 第一句已显示，索引从 1 开始
    }
}