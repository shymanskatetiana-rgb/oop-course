using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AppointmentProcessor
{
    private readonly List<Action<Appointment>> _actions = new();

    public int ActionsCount
    {
        get { return _actions.Count; }
    }

    public AppointmentProcessor Run(Action<Appointment> action)
    {
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        _actions.Add(action);
        return this;
    }

    public AppointmentProcessor RunIf(Func<Appointment, bool> predicate, Action<Appointment> action)
    {
        if (predicate == null)
            throw new ArgumentNullException(nameof(predicate));
        if (action == null)
            throw new ArgumentNullException(nameof(action));

        _actions.Add(a =>
        {
            if (predicate(a))
            {
                action(a);
            }
        });

        return this;
    }

    public AppointmentProcessor Combine(Action<Appointment> first, Action<Appointment> second)
    {
        if (first == null)
            throw new ArgumentNullException(nameof(first));
        if (second == null)
            throw new ArgumentNullException(nameof(second));

        _actions.Add(a =>
        {
            first(a);
            second(a);
        });

        return this;
    }

    public void Execute(IEnumerable<Appointment> source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        foreach (Appointment appointment in source)
        {
            foreach (Action<Appointment> action in _actions)
            {
                action(appointment);
            }
        }
    }

    public void Clear()
    {
        _actions.Clear();
    }
}