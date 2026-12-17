using UnityEngine;
using UnityEngine.UI;

// Script for the MenuStat prefab
public class StatDisplay : MonoBehaviour
{
    [SerializeField] private Text value;

    public void Set(string text) => value.text = text;
}
