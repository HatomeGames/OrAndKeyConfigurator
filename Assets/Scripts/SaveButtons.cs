using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class SaveButtons : MonoBehaviour
{
    public event Action OnButtonSaveClicked;
    public event Action OnButtonLoadClicked;
    public event Action OnButtonRevertClicked;

    [SerializeField] KeyConfigManager keyConfigManager;
    [SerializeField] Button buttonSave;
    [SerializeField] Button buttonLoad;
    [SerializeField] Button buttonRevert;

    void Awake()
    {
        buttonSave.onClick.AddListener(() => OnButtonSaveClicked());
        buttonLoad.onClick.AddListener(() => OnButtonLoadClicked());
        buttonRevert.onClick.AddListener(() => OnButtonRevertClicked());

        OnButtonSaveClicked += keyConfigManager.Save;
        OnButtonLoadClicked += keyConfigManager.Load;
        OnButtonRevertClicked += keyConfigManager.RevertAll;
    }

    void OnDestroy()
    {
        OnButtonSaveClicked -= keyConfigManager.Save;
        OnButtonLoadClicked -= keyConfigManager.Load;
        OnButtonRevertClicked -= keyConfigManager.RevertAll;
    }
}
