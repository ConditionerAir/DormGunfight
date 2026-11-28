using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLighting : MonoBehaviour
{
    public StarterAssets.StarterAssetsInputs _input;
    public GameObject 手电筒;
    public static PlayerLighting Instance { get; private set; }
    private void Start()
    {
        _input = GetComponentInParent<StarterAssets.StarterAssetsInputs>();
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.O))
        {
            手电筒.SetActive(!手电筒.activeSelf);
        }
    }
}
