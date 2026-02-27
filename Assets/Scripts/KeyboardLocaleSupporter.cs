using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class KeyboardLocaleSupporter : MonoBehaviour
{
    public event Action OnKeyboardLocaleChanged;

    List<Key> ignoredKeys = new();
    public IReadOnlyList<Key> IgnoredKeys => ignoredKeys;

    [SerializeField] TMP_Dropdown keyboardLocaleDropdown;

    Dictionary<string, string> replaceDisplayKeys = new();

    readonly List<Key> ignoredKeysJIS = new()
    {
        Key.IMESelected,
        Key.Backquote,
    };
    readonly Dictionary<string, string> replaceDisplayKeysJIS = new()
    {
        { "equals", "caret" },
        { "quote", "coron" },
        { "leftBracket", "atmark" },
        { "rightBracket", "leftBracket" },
        { "backslash", "rightBracket" },
        { "OEM2", "backslash" },
    };

    void Awake()
    {
        keyboardLocaleDropdown.value = 0;

        keyboardLocaleDropdown.onValueChanged.AddListener(value =>
        {
            switch (value)
            {
                case 1:
                    ignoredKeys = ignoredKeysJIS;
                    replaceDisplayKeys = replaceDisplayKeysJIS;
                    break;
                default:
                    ignoredKeys = new();
                    replaceDisplayKeys = new();
                    break;
            }
            OnKeyboardLocaleChanged.Invoke();
        });

        switch (GetCultureName())
        {
            case "ja-JP":
                keyboardLocaleDropdown.value = 1;
                break;
        }
    }

    string GetCultureName()
    {
#if UNITY_STANDALONE_WIN
        return CultureInfo.CurrentCulture.Name;
#else
        return null;
#endif
    }

    public string ConvertIconPathForCurrentLocale(string iconPath)
    {
        foreach (var replace in replaceDisplayKeys)
        {
            iconPath = iconPath.Replace(replace.Key, replace.Value);
        }
        return iconPath;
    }
}
