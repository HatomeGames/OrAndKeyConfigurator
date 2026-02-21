using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

public class GroupsBuilder
{
    bool containsKeyboard = false;
    bool containsMouse = false;
    bool containsGamepad = false;

    public void AddDevice(InputDevice device)
    {
        if (device is Keyboard) containsKeyboard = true;
        if (device is Mouse) containsMouse = true;
        if (device is Gamepad) containsGamepad = true;
    }

    public string BuildGroups()
    {
        List<string> list = new();
        if (containsKeyboard) list.Add("Keyboard&Mouse");
        if (containsMouse)
        {
            list.Add("Keyboard&Mouse");
            list.Add("Gamepad&Mouse");
        }
        if (containsGamepad)
        {
            list.Add("Gamepad&Mouse");
            list.Add("Gamepad");
        }
        return string.Join(';', list.Distinct());
    }
}

public enum EscapeAction
{
    cancel, bindNone
}

public class AndRebindOperation : IDisposable
{
    public bool Listening { get; private set; }

    readonly List<string> pressedLayoutPaths = new(3);
    readonly GroupsBuilder groupsBuilder = new();
    InputAction action;
    InputBinding binding;
    IReadOnlyList<Key> ignoredKeys;
    Action<IReadOnlyList<string>> onUpdate;
    Action<InputBinding> onComplete;
    Action onCancel;
    bool useEscapeAction = false;
    EscapeAction escapeAction = EscapeAction.bindNone;

    const float THRESHOLD = 0.5f;

    public AndRebindOperation(InputAction action, InputBinding binding, IReadOnlyList<Key> ignoredKeys)
    {
        this.action = action;
        this.binding = binding;
        this.ignoredKeys = ignoredKeys;
        if (binding.isPartOfComposite) throw new Exception("A part of composite bind is not allowed to AND Rebinding!");
    }
    public AndRebindOperation OnUpdate(Action<IReadOnlyList<string>> onUpdate)
    {
        this.onUpdate = onUpdate;
        return this;
    }
    public AndRebindOperation OnComplete(Action<InputBinding> onComplete)
    {
        this.onComplete = onComplete;
        return this;
    }
    public AndRebindOperation OnCancel(Action onCancel)
    {
        this.onCancel = onCancel;
        return this;
    }
    public AndRebindOperation WithEscapeAction(EscapeAction escapeAction)
    {
        this.escapeAction = escapeAction;
        useEscapeAction = true;
        return this;
    }
    public AndRebindOperation Start()
    {
        if (Listening) return this;
        Listening = true;

        InputSystem.onEvent += OnInputEvent;
        return this;
    }

    // 置き換え前のバインディングを削除
    void RemoveCurrentBinding()
    {
        if (binding.isComposite)
        {
            var childSyntax = action.ChangeBinding(binding).NextBinding();
            while (childSyntax.valid && childSyntax.binding.isPartOfComposite)
            {
                childSyntax.Erase();
                childSyntax = childSyntax.NextBinding();
            }
        }
        action.ChangeBinding(binding).Erase();
    }

    void Complete()
    {
        if (!Listening) return;
        Listening = false;

        RemoveCurrentBinding();

        string groups = groupsBuilder.BuildGroups();

        if (pressedLayoutPaths.Count == 1)
        {
            // 単一バインディングを追加
            var newBinding = new InputBinding { path = pressedLayoutPaths[0], groups = groups };
            action.AddBinding(newBinding);

            onComplete?.Invoke(newBinding);
        }
        else if (pressedLayoutPaths.Count == 2)
        {
            // OneModifierバインディングを追加
            var composite = action.AddCompositeBinding("OneModifier");
            composite.With("Modifier", pressedLayoutPaths[0], groups);
            composite.With("Binding", pressedLayoutPaths[1], groups);
            var newBinding = action.bindings[composite.bindingIndex];

            onComplete?.Invoke(newBinding);
        }
        else if (pressedLayoutPaths.Count == 3)
        {
            // TwoModifiersバインディングを追加
            var composite = action.AddCompositeBinding("TwoModifiers");
            composite.With("Modifier1", pressedLayoutPaths[0], groups);
            composite.With("Modifier2", pressedLayoutPaths[1], groups);
            composite.With("Binding", pressedLayoutPaths[2], groups);
            var newBinding = action.bindings[composite.bindingIndex];

            onComplete?.Invoke(newBinding);
        }

        Dispose();
    }

    public void Cancel()
    {
        if (!Listening) return;
        Listening = false;

        onCancel?.Invoke();
        Dispose();
    }

    public void BindNone()
    {
        if (!Listening) return;
        Listening = false;

        RemoveCurrentBinding();

        var noneBinding = new InputBinding { path = "<None>" };
        action.AddBinding(noneBinding);

        onComplete?.Invoke(noneBinding);
        Dispose();
    }

    public void Dispose()
    {
        InputSystem.onEvent -= OnInputEvent;
    }

    void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
    {
        if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;

        foreach (var control in device.allControls)
        {
            if (control.synthetic) continue;

            if (control is KeyControl key && ignoredKeys.Contains(key.keyCode)) continue;

            switch (control)
            {
                case ButtonControl button:
                    if (!button.ReadValueFromEvent(eventPtr, out float valueButton)) continue;
                    string layoutPathButton;
                    if (control.path.Contains("/dpad")) layoutPathButton = $"<{GameInput.GetTopLayout(control.device.layout)}>/dpad/{control.name}";
                    else layoutPathButton = $"<{GameInput.GetTopLayout(control.device.layout)}>/{control.name}";
                    if (valueButton > THRESHOLD)
                    {
                        if (useEscapeAction && control == Keyboard.current.escapeKey)
                        {
                            if (escapeAction == EscapeAction.cancel) Cancel();
                            else BindNone();
                            return;
                        }

                        if (pressedLayoutPaths.Count >= 3) continue;
                        if (pressedLayoutPaths.Contains(layoutPathButton)) continue;
                        pressedLayoutPaths.Add(layoutPathButton);
                        groupsBuilder.AddDevice(control.device);
                        onUpdate?.Invoke(pressedLayoutPaths);
                    }
                    else if (pressedLayoutPaths.Contains(layoutPathButton))
                    {
                        Complete();
                        return;
                    }
                    break;
                case Vector2Control vector:
                    if (control.device is not Gamepad) continue;
                    if (control.path.Contains("/dpad")) continue;
                    if (!vector.ReadValueFromEvent(eventPtr, out Vector2 valueVector)) continue;
                    string layoutPathVector = $"<{GameInput.GetTopLayout(control.device.layout)}>/{control.path.Substring(control.device.name.Length + 2)}";
                    string layoutPathVectorWithDirection;
                    if (Mathf.Abs(valueVector.x) > Mathf.Abs(valueVector.y))
                    {
                        layoutPathVectorWithDirection = layoutPathVector + (valueVector.x > 0 ? "/right" : "/left");
                    }
                    else
                    {
                        layoutPathVectorWithDirection = layoutPathVector + (valueVector.y > 0 ? "/up" : "/down");
                    }
                    if (valueVector.sqrMagnitude > THRESHOLD * THRESHOLD)
                    {
                        if (pressedLayoutPaths.Count >= 3) continue;
                        if (pressedLayoutPaths.Contains(layoutPathVectorWithDirection)) continue;
                        pressedLayoutPaths.Add(layoutPathVectorWithDirection);
                        groupsBuilder.AddDevice(control.device);
                        onUpdate?.Invoke(pressedLayoutPaths);
                    }
                    else if (pressedLayoutPaths.Contains(layoutPathVector + "/right")
                          || pressedLayoutPaths.Contains(layoutPathVector + "/left")
                          || pressedLayoutPaths.Contains(layoutPathVector + "/up")
                          || pressedLayoutPaths.Contains(layoutPathVector + "/down"))
                    {
                        Complete();
                        return;
                    }
                    break;
                default:
                    continue;
            }
        }
    }
}
