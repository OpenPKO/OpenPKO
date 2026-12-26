using System;
using System.Collections.Generic;

namespace OpenPKO.Client.Core;

internal class Setting<T>(SettingsFile file, string name, Func<T> createDefault, T value)
{
    public event Action? Changed;

    public T Value { get; private set; } = value;

    public void Change(T changed)
    {
        file.Save(name, createDefault, _ => changed);
        ChangeValue(changed);
    }

    public void Reset()
    {
        file.Remove(name);
        ChangeValue(createDefault());
    }

    public void Change(Action<T> change)
    {
        change(Value);
        file.Save(name, createDefault, saved =>
        {
            change(saved);

            return saved;
        });
    }

    private void ChangeValue(T changed)
    {
        var isChanged = !EqualityComparer<T>.Default.Equals(Value, changed);
        Value = changed;

        if (isChanged)
        {
            Changed?.Invoke();
        }
    }
}
