using UnityEngine;
using UnityEngine.UI;

// A small label with a big value under it (the MenuStat prefab). The label is set in the prefab.
public class StatDisplay : MonoBehaviour
{
    [SerializeField] private Text value;

    public void Set(string text) => value.text = text;
}
