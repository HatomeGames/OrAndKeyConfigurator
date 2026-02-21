using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;

[Serializable]
public struct SerializedBinding
{
    public string Path;
    public string Groups;
    public string CompositeName;

    public SerializedBinding(string path, string groups, string compositeName = "null")
    {
        Path = path ?? "null";
        Groups = groups ?? "null";
        CompositeName = compositeName ?? "null";
    }
}

[Serializable]
public struct AndSerializedBinding
{
    public List<SerializedBinding> BindingPairs;

    public AndSerializedBinding(List<SerializedBinding> bindingPairs)
    {
        BindingPairs = bindingPairs;
    }

    public AndSerializedBinding(SerializedBinding bindingPair)
    {
        BindingPairs = new List<SerializedBinding> { bindingPair };
    }
}

[Serializable]
public struct OrSerializedBinding
{
    public int BindingSlotIndex;
    public string Name;
    public List<AndSerializedBinding> AndBindings;

    public OrSerializedBinding(int bindingSlotIndex, string name, List<AndSerializedBinding> andBindings)
    {
        BindingSlotIndex = bindingSlotIndex;
        Name = name ?? "null";
        AndBindings = andBindings;
    }

    public OrSerializedBinding(int bindingSlotIndex, string name, AndSerializedBinding andBinding)
    {
        BindingSlotIndex = bindingSlotIndex;
        Name = name ?? "null";
        AndBindings = new List<AndSerializedBinding> { andBinding };
    }
}

[Serializable]
public struct ActionSerializedBinding
{
    public string ActionName;
    public string ActionMapName;
    public List<OrSerializedBinding> OrBindings;

    public ActionSerializedBinding(string actionName, string actionMapName, List<OrSerializedBinding> orBindings)
    {
        ActionName = actionName;
        ActionMapName = actionMapName;
        OrBindings = orBindings;
    }
}

[Serializable]
public struct KeyConfig
{
    public List<ActionSerializedBinding> ActionSerializedBindings;

    public KeyConfig(List<ActionSerializedBinding> actionSerializedBindings)
    {
        ActionSerializedBindings = actionSerializedBindings;
    }
}

public static class SerializedBindingExtensions
{
    public static ActionSerializedBinding ReadBindings(this InputAction action)
    {
        List<OrSerializedBinding> orBindings = new();

        for (var i = 0; i < action.bindings.Count; i++)
        {
            var binding = action.bindings[i];

            if (!binding.isComposite)
            {
                orBindings.Add(new(i, binding.name, new AndSerializedBinding(new SerializedBinding(binding.path, binding.groups))));
            }
            else
            {
                AndSerializedBinding andBinding = new(new List<SerializedBinding>());

                for (int j = i + 1; j < action.bindings.Count; j++)
                {
                    var child = action.bindings[j];
                    if (!child.isPartOfComposite) break;

                    andBinding.BindingPairs.Add(new SerializedBinding(child.path, child.groups, child.name));
                }

                orBindings.Add(new(i, binding.GetNameOfComposite(), andBinding));
                i += andBinding.BindingPairs.Count;
            }
        }

        return new ActionSerializedBinding(action.actionMap.name, action.name, orBindings);
    }

    public static void WriteBindings(this InputAction action, ActionSerializedBinding bindings)
    {
        // 既存のBindingを全て削除
        while (action.bindings.Count > 0)
        {
            action.ChangeBinding(0).Erase();
        }

        foreach (var orBinding in bindings.OrBindings.OrderBy(b => b.BindingSlotIndex))
        {
            foreach (var andBinding in orBinding.AndBindings)
            {
                if (andBinding.BindingPairs.Count == 1)
                {
                    action.AddBinding(new InputBinding
                    {
                        name = orBinding.Name,
                        path = andBinding.BindingPairs[0].Path != "null" ? andBinding.BindingPairs[0].Path : null,
                        groups = andBinding.BindingPairs[0].Groups != "null" ? andBinding.BindingPairs[0].Groups : null,
                    });
                }
                else
                {
                    var composite = action.AddCompositeBinding(orBinding.Name);
                    for (int i = 0; i < andBinding.BindingPairs.Count; i++)
                    {
                        var path = andBinding.BindingPairs[i].Path;
                        var groups = andBinding.BindingPairs[i].Groups;
                        composite.With(andBinding.BindingPairs[i].CompositeName, path != "null" ? path : null, groups != "null" ? groups : null);
                    }
                }
            }
        }
    }
}
