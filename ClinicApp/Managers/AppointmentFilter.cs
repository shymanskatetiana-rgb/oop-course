using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AppointmentFilter
{
    private Func<Appointment, bool>? _predicate;

    public bool IsEmpty
    {
        get { return _predicate == null; }
    }

    public int Conditions { get; private set; }

    public AppointmentFilter Add(Func<Appointment, bool> predicate)
    {
        if (predicate == null)
            throw new ArgumentNullException(nameof(predicate));
        Func<Appointment, bool>? current = _predicate;

        if (current == null)
        {
            _predicate = predicate;
        }
        else
        {
            _predicate = a => current(a) && predicate(a);
        }

        Conditions++;
        return this;
    }

    public AppointmentFilter And(Func<Appointment, bool> predicate)
    {
        return Add(predicate);
    }

    public AppointmentFilter Or(Func<Appointment, bool> predicate)
    {
        if (predicate == null)
            throw new ArgumentNullException(nameof(predicate));

        Func<Appointment, bool>? current = _predicate;

        if (current == null)
        {
            _predicate = predicate;
        }
        else
        {
            _predicate = a => current(a) || predicate(a);
        }

        Conditions++;
        return this;
    }

    public AppointmentFilter Negate()
    {
        Func<Appointment, bool>? current = _predicate;

        if (current != null)
        {
            _predicate = a => !current(a);
        }

        return this;
    }

    public IEnumerable<Appointment> Apply(IEnumerable<Appointment> source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        Func<Appointment, bool>? current = _predicate;
        if (current == null)
        {
            return source;
        }

        return source.Where(current);
    }

    public void Reset()
    {
        _predicate = null;
        Conditions = 0;
    }
}