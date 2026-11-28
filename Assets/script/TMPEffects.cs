using UnityEngine;
using TMPro;
using System;

/// <summary>
/// TMP 文字效果合集。
/// ★ 安全修复：加入严格的越界检测，防止 TMP 重新排版时顶点索引越界导致崩溃。
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class TMPEffects : MonoBehaviour
{
    [Header("1. 顶点噪声抖动")]
    public bool useNoise = false;
    [Range(0f, 50f)] public float noiseStrength = 3f;
    [Range(0.1f, 20f)] public float noiseSpeed = 1f;

    [Header("2. 波浪起伏")]
    public bool useWave = false;
    [Range(0f, 50f)] public float waveAmplitude = 5f;
    [Range(0.1f, 20f)] public float waveFrequency = 2f;
    [Range(0.1f, 10f)] public float waveSpeed = 2f;

    [Header("3. 缩放呼吸")]
    public bool useBreath = false;
    [Range(0f, 1f)] public float breathAmount = 0.05f;
    [Range(0.1f, 10f)] public float breathSpeed = 1f;

    [Header("4. 颜色渐变")]
    public bool useGradient = false;

    public enum GradientMode
    {
        Horizontal,
        Vertical,
        Radial,
        Time,
        Sweep
    }
    public GradientMode gradientMode = GradientMode.Sweep;

    public Gradient gradient = new Gradient();

    [Range(0.1f, 10f)] public float gradientSpeed = 1f;
    [Range(0f, 1f)] public float gradientSmooth = 1f;

    [Header("5. 发光增强")]
    public bool useGlow = false;
    [Range(0f, 5f)] public float glowIntensity = 1.5f;
    [Range(0.1f, 10f)] public float glowPulseSpeed = 2f;

    private TMP_Text text;

    private Vector3[][] originalVertices;
    private Color32[] originalColors;

    private bool hasCached = false;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    private void LateUpdate()
    {
        if (text == null) return;

        // 如果所有特效都没开启，直接退出
        if (!useNoise && !useWave && !useBreath && !useGradient && !useGlow)
            return;

        TMP_TextInfo textInfo = text.textInfo;
        if (textInfo.characterCount == 0) return;

        // 检测文本是否重新生成、或者缓存数组越界
        bool needRecache = text.havePropertiesChanged || !hasCached;

        if (!needRecache)
        {
            if (originalVertices == null || originalVertices.Length < textInfo.meshInfo.Length)
            {
                needRecache = true;
            }
            else
            {
                for (int i = 0; i < textInfo.meshInfo.Length; i++)
                {
                    if (originalVertices[i] == null || originalVertices[i].Length < textInfo.meshInfo[i].vertices.Length)
                    {
                        needRecache = true;
                        break;
                    }
                }
            }
        }

        if (needRecache)
        {
            text.ForceMeshUpdate();
            CacheOriginalData();
            text.havePropertiesChanged = false;
        }

        float time = Time.time;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;

            Vector3[] sourceVertices = textInfo.meshInfo[materialIndex].vertices;
            Color32[] sourceColors = textInfo.meshInfo[materialIndex].colors32;

            // ★ 核心安全修复 1：判断顶点缓存数组长度是否足够，不够直接跳过这帧。
            if (originalVertices == null || materialIndex >= originalVertices.Length) continue;
            Vector3[] originalVerts = originalVertices[materialIndex];
            if (originalVerts == null || vertexIndex + 3 >= originalVerts.Length)
            {
                needRecache = true; // 标记下一帧强制刷新
                continue;
            }

            // 从缓存还原基准顶点
            for (int j = 0; j < 4; j++)
                sourceVertices[vertexIndex + j] = originalVerts[vertexIndex + j];

            // 字符中心点
            Vector3 charCenter = Vector3.zero;
            for (int j = 0; j < 4; j++)
                charCenter += sourceVertices[vertexIndex + j];
            charCenter /= 4f;

            // ---------- 顶点噪声 ----------
            if (useNoise)
            {
                float seedX = i * 1.37f;
                float seedY = i * 2.13f;
                float t = time * noiseSpeed;

                float offsetX = (Mathf.PerlinNoise(seedX + t, seedY) * 2f - 1f) * noiseStrength;
                float offsetY = (Mathf.PerlinNoise(seedX, seedY + t) * 2f - 1f) * noiseStrength;
                Vector3 offset = new Vector3(offsetX, offsetY, 0);

                for (int j = 0; j < 4; j++)
                    sourceVertices[vertexIndex + j] += offset;
            }

            // ---------- 波浪 ----------
            if (useWave)
            {
                float waveY = Mathf.Sin(time * waveSpeed + i * waveFrequency) * waveAmplitude;
                Vector3 waveOffset = new Vector3(0, waveY, 0);

                for (int j = 0; j < 4; j++)
                    sourceVertices[vertexIndex + j] += waveOffset;
            }

            // ---------- 缩放呼吸 ----------
            if (useBreath)
            {
                float scale = 1f + Mathf.Sin(time * breathSpeed + i * 0.5f) * breathAmount;

                for (int j = 0; j < 4; j++)
                {
                    Vector3 dir = sourceVertices[vertexIndex + j] - charCenter;
                    sourceVertices[vertexIndex + j] = charCenter + dir * scale;
                }
            }

            // ---------- 颜色处理 ----------
            if (useGradient || useGlow)
            {
                int colorOffset = 0;
                for (int m = 0; m < materialIndex; m++)
                    colorOffset += textInfo.meshInfo[m].vertices.Length;

                int targetColorIndex = colorOffset + vertexIndex;

                // ★ 核心安全修复 2：检查颜色缓存是否越界
                Color32 charColor = sourceColors[vertexIndex];
                if (originalColors != null && targetColorIndex < originalColors.Length)
                {
                    charColor = originalColors[targetColorIndex];
                }
                else
                {
                    needRecache = true; // 标记下一帧强制刷新
                }

                if (useGradient)
                {
                    float t = 0f;

                    switch (gradientMode)
                    {
                        case GradientMode.Horizontal:
                            t = (float)i / Mathf.Max(1, textInfo.characterCount - 1);
                            break;
                        case GradientMode.Vertical:
                            t = 1f - (float)i / Mathf.Max(1, textInfo.characterCount - 1);
                            break;
                        case GradientMode.Radial:
                            float half = textInfo.characterCount * 0.5f;
                            t = Mathf.Abs(i - half) / half;
                            break;
                        case GradientMode.Time:
                            t = Mathf.Repeat(time * gradientSpeed, 1f);
                            break;
                        case GradientMode.Sweep:
                            float phase = (float)i / Mathf.Max(1, textInfo.characterCount);
                            t = 0.5f + 0.5f * Mathf.Sin((time * gradientSpeed - phase) * Mathf.PI * 2f);
                            break;
                    }

                    if (gradientSmooth > 0f)
                        t = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), gradientSmooth);

                    Color gradColor = gradient.Evaluate(Mathf.Clamp01(t));
                    gradColor.a = charColor.a / 255f;
                    charColor = gradColor;
                }

                if (useGlow)
                {
                    float pulse = 1f + Mathf.Sin(time * glowPulseSpeed) * 0.3f;
                    float boost = glowIntensity * pulse;

                    charColor.r = (byte)Mathf.Clamp(charColor.r * boost, 0, 255);
                    charColor.g = (byte)Mathf.Clamp(charColor.g * boost, 0, 255);
                    charColor.b = (byte)Mathf.Clamp(charColor.b * boost, 0, 255);
                }

                for (int j = 0; j < 4; j++)
                    sourceColors[vertexIndex + j] = charColor;
            }
        }

        // 强制标记刷新，确保下一帧缓存一定安全
        if (needRecache)
        {
            text.havePropertiesChanged = true;
        }

        // 提交渲染
        if (useGradient || useGlow)
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        else
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    private void CacheOriginalData()
    {
        TMP_TextInfo textInfo = text.textInfo;
        if (textInfo.meshInfo == null) return;

        if (originalVertices == null || originalVertices.Length < textInfo.meshInfo.Length)
        {
            originalVertices = new Vector3[textInfo.meshInfo.Length][];
        }
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            int len = textInfo.meshInfo[i].vertices.Length;
            if (originalVertices[i] == null || originalVertices[i].Length < len)
            {
                originalVertices[i] = new Vector3[len];
            }
            Array.Copy(textInfo.meshInfo[i].vertices, originalVertices[i], len);
        }

        int totalVertices = 0;
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
            totalVertices += textInfo.meshInfo[i].vertices.Length;

        if (originalColors == null || originalColors.Length < totalVertices)
        {
            originalColors = new Color32[totalVertices];
        }

        int idx = 0;
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            Color32[] colors = textInfo.meshInfo[i].colors32;
            Array.Copy(colors, 0, originalColors, idx, colors.Length);
            idx += colors.Length;
        }

        hasCached = true;
    }
}