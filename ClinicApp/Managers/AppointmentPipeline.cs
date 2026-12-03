using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AppointmentPipeline
{
    private readonly AppointmentFilter _filter;
    private readonly AppointmentProcessor _processor;

    public AppointmentPipeline()
    {
        _filter = new AppointmentFilter();
        _processor = new AppointmentProcessor();
    }

    public int FilterCount
    {
        get { return _filter.Conditions; }
    }

    public int ActionCount
    {
        get { return _processor.ActionsCount; }
    }

    public AppointmentPipeline Filter(Func<Appointment, bool> predicate)
    {
        _filter.Add(predicate);
        return this;
    }

    public AppointmentPipeline Then(Action<Appointment> action)
    {
        _processor.Run(action);
        return this;
    }

    public int Execute(IEnumerable<Appointment> source)
    {
        if (source == null)
            throw new ArgumentNullException(nameof(source));

        Appointment[] selected = _filter.Apply(source).ToArray();
        _processor.Execute(selected);
        return selected.Length;
    }

    public void Reset()
    {
        _filter.Reset();
        _processor.Clear();
    }
}