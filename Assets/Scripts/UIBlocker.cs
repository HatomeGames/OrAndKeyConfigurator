using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIBlocker : MonoBehaviour
{
    [SerializeField] TMP_Text textTop;
    [SerializeField] TMP_Text textMiddle;
    [SerializeField] TMP_Text textBottom;

    public void Show(bool show)
    {
        gameObject.SetActive(show);
        if (!show)
        {
            textTop.SetText("");
            textMiddle.SetText("");
            textBottom.SetText("");
        }
    }

    public UIBlocker SetTopText(string text)
    {
        textTop.SetText(text);
        return this;
    }

    public UIBlocker SetMiddleText(string text)
    {
        textMiddle.SetText(text);
        return this;
    }

    public UIBlocker SetBottomText(string text)
    {
        textBottom.SetText(text);
        return this;
    }
}
