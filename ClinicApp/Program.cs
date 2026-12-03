using System;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;
using ClinicApp;
using ClinicApp.Enums;
using ClinicApp.Managers;
using ClinicApp.Models;
using ClinicApp.Utils;
using ClinicApp.Interfaces;
using ClinicApp.Comparators;
using ClinicApp.Events;
using ClinicApp.Extensions;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

Clinic clinic = new Clinic("Медична Клініка");
clinic.Appointments.AppointmentBooked += OnAppointmentBookedConsole;

static void OnAppointmentBookedConsole(object? sender, AppointmentEventArgs e)
{
    Console.WriteLine($"[EVENT] Запис #{e.AppointmentId} створено: пацієнт #{e.PatientId} → лікар #{e.DoctorId}, {e.ScheduledAt:dd.MM.yyyy HH:mm}");
}

DateTime today = DateTime.Today;

clinic.Patients.Add(new Patient("Іван", "Петренко", today.AddYears(-41), BloodType.APositive, "0501234567"));
clinic.Patients.Add(new Patient("Олена", "Коваль", today.AddYears(-33), BloodType.BNegative, "0672345678"));
clinic.Patients.Add(new Patient("Максим", "Бойко", today.AddYears(-16), BloodType.OPositive, "0933456789"));
clinic.Patients.Add(new Patient("Марія", "Ткач"));

clinic.Doctors.Add(new Doctor("Олег", "Сидоренко", Speciality.Cardiology, "LIC-001", "0441234567"));
clinic.Doctors.Add(new Doctor("Наталія", "Мороз", Speciality.Neurology, "LIC-002", "0442345678"));
clinic.Doctors.Add(new Doctor("Андрій", "Власенко", Speciality.Pediatrics, "LIC-003", "0443456789"));

clinic.Appointments.Book(1, 1, DateTime.Today.AddHours(10), 30);
clinic.Appointments.BookUrgent(2, 2, DateTime.Today.AddHours(11), "біль у грудях", 45);
clinic.Appointments.BookSpecialist(3, 3, DateTime.Today.AddHours(12), "кардіологія", 60);

WorkSchedule morning = new WorkSchedule(8, 16);
WorkSchedule copy = morning;
copy = new WorkSchedule(9, 18);
Console.WriteLine(morning);
Console.WriteLine(copy);
Console.WriteLine(morning.IsNow);

Doctor[] cardiologists = clinic.Doctors.FindBySpeciality(Speciality.Cardiology);
Doctor[] foundDocs = clinic.Doctors.FindBySpeciality("кардіо");
Appointment[] appToday = clinic.Appointments.GetByDate(DateTime.Today.Year, DateTime.Today.Month, DateTime.Today.Day);

if (clinic.Patients.TryFindById(1, out Patient patient))
{
    Console.WriteLine($"Знайдено: {patient.FullName}");
}
else
{
    Console.WriteLine("Пацієнта не знайдено.");
}

string unknownName = clinic.Patients.FindById(99)?.FullName ?? "не знайдено";
Console.WriteLine(unknownName);

// Пацієнт #1 — найбагатша картка
clinic.MedicalRecords.Add(new Diagnosis(1, 1, DateTime.Today.AddDays(-30), "I10", "Гіпертонічна хвороба", true));
clinic.MedicalRecords.Add(new Diagnosis(1, 1, DateTime.Today.AddDays(-5), "J06.9", "Гострий ринофарингіт", false));
clinic.MedicalRecords.Add(new LabResult(1, 1, DateTime.Today.AddDays(-10), "Гемоглобін", 145, "г/л", "120–160", true));
clinic.MedicalRecords.Add(new LabResult(1, 1, DateTime.Today.AddDays(-8), "Холестерин", 6.2, "ммоль/л", "< 5.2", false));
clinic.MedicalRecords.Add(new Prescription(1, 1, DateTime.Today.AddDays(-5), "Лізиноприл", "10 мг", 30, "1 раз на добу вранці"));

// Пацієнт #2 — завершений рецепт
clinic.MedicalRecords.Add(new Prescription(2, 2, DateTime.Today.AddDays(-40), "Аспірин", "500 мг", 10));

// Пацієнт #3 — один запис (для перевірки, що порожніх розділів немає)
clinic.MedicalRecords.Add(new Diagnosis(3, 3, DateTime.Today.AddDays(-3), "K29.7", "Гастрит", false));

Console.WriteLine("\n== new vs override ==");
UrgentAppointment urgentObj = new UrgentAppointment(1, 1, DateTime.Today, "тест");
Appointment appObj = urgentObj;

Console.WriteLine($"Через Appointment: {appObj.GetDescription()} | пріоритет {appObj.GetPriority()}");
Console.WriteLine($"Через UrgentAppointment: {urgentObj.GetDescription()} | пріоритет {urgentObj.GetPriority()}");

// 1. GetDescription() дає "Терміновий", бо він virtual/override.
// 2. GetPriority() дає 3, бо він прихований через new (дивиться на тип змінної).
// 3. Для поліморфізму GetPriority треба зробити його virtual в Appointment і override в UrgentAppointment.

// ТЕСТ VIP-ЗНИЖКИ (Задача 5)
Console.WriteLine("\n== VIP-знижка ==");
RegularAppointment regularVip = new RegularAppointment(1, 1, DateTime.Today, 30);
regularVip.DiscountMultiplier = 0.8m;
Console.WriteLine($"Звичайний VIP (30 хв): {regularVip.GetCost():F2} грн");
// 300 * 0.8 = 240.00

UrgentAppointment urgentVip = new UrgentAppointment(1, 1, DateTime.Today, "тест", 30);
urgentVip.DiscountMultiplier = 0.8m;
Console.WriteLine($"Терміновий VIP (30 хв): {urgentVip.GetCost():F2} грн");
// (300 * 0.8) * 1.5 = 360.00

if (clinic.Session.Exists())
{
    Console.Write("Знайдено збережену сесію. Завантажити? (y/n): ");
    string? loadAnswer = Console.ReadLine();
    if (loadAnswer != null && loadAnswer.Trim().ToLower() == "y")
    {
        int loaded = clinic.Session.Load(clinic);
        Console.WriteLine($"Завантажено {loaded} пацієнтів.");
    }
}

RunMainMenu(clinic);

static void RunMainMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n╔══════════════════════════════════════════════╗");
        Console.WriteLine("║                МЕДИЧНА КЛІНІКА               ║");
        Console.WriteLine("╠══════════════════════════════════════════════╣");
        Console.WriteLine("║ 1. Пацієнти          — реєстрація, пошук     ║");
        Console.WriteLine("║ 2. Лікарі            — персонал, розклад     ║");
        Console.WriteLine("║ 3. Записи            — прийоми, скасування   ║");
        Console.WriteLine("║ 4. Медична картка    — діагнози, рецепти     ║");
        Console.WriteLine("║ 5. Рахунки           — оплата, борги         ║");
        Console.WriteLine("║ 6. Черга             — очікування, прийом    ║");
        Console.WriteLine("║ 7. Звіт              — загальна статистика   ║");
        Console.WriteLine("║ 8. Аналітика         — статистика та звіти   ║");
        Console.WriteLine("║ 9. Плани лікування   — рефлексія, атрибути   ║");
        Console.WriteLine("║ 10. Файли            — журнал, звіти, імпорт ║");
        Console.WriteLine("║ 11. Звіти            — LINQ: групи, топ      ║");
        Console.WriteLine("║ 12. Фільтри          — Func, Action, Pipeline║");
        Console.WriteLine("║ 0. Вихід                                     ║");
        Console.WriteLine("╚══════════════════════════════════════════════╝");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1": RunPatientMenu(clinic); 
                break;
            case "2": RunDoctorMenu(clinic); 
                break;
            case "3": RunAppointmentMenu(clinic); 
                break;
            case "4":
                RunMedicalRecordsMenu(clinic);
                break;
            case "5":
                RunBillingMenu(clinic);
                break;
            case "6":
                WaitingRoomMenu(clinic);
                break;
            case "7":
                clinic.GenerateReport();
                break;
            case "8":
                AnalyticsMenu(clinic);
                break;
            case "9":
                RunTreatmentPlanMenu(clinic);
                break;
            case "10":
                RunFilesMenu(clinic);
                break;
            case "11":
                ReportsMenu(clinic);
                break;
            case "12":
                FunctionalMenu(clinic);
                break;
        }
    }

    clinic.Tracker.PrintSummary();
    clinic.Tracker.SaveSummary();

    Console.Write("Зберегти сесію? (y/n): ");

    string? saveAnswer = Console.ReadLine();
    if (saveAnswer != null && saveAnswer.Trim().ToLower() == "y")
    {
        clinic.Session.Save(clinic);
        Console.WriteLine("Сесію збережено.");
    }
}

static void FunctionalMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n── Фільтри ─────────────────────");
        Console.WriteLine("1. Неоплачені прийоми і загальна сума");
        Console.WriteLine("2. Майбутні записи дорожчі за N грн");
        Console.WriteLine("3. Повнолітні пацієнти");
        Console.WriteLine("4. Лікарі з хоч одним записом");
        Console.WriteLine("5. Термінові і майбутні");
        Console.WriteLine("6. Термінові або прострочені");
        Console.WriteLine("7. Дві дії над кожним записом");
        Console.WriteLine("8. Повний пайплайн: фільтр → дія");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                {
                    Appointment[] unpaid = clinic.Appointments.GetAll().Unpaid().ToArray();
                    foreach (Appointment a in unpaid) Console.WriteLine(a);
                    Console.WriteLine($"Неоплачених: {unpaid.Length}, загальна сума: {unpaid.TotalCost():F2} грн");
                    break;
                }
            case "2":
                {
                    decimal threshold = ReadDecimal("Поріг, грн: ");
                    Appointment[] found = clinic.Appointments.GetAll().Upcoming().CostAbove(threshold).ToArray();
                    foreach (Appointment a in found) Console.WriteLine(a);
                    Console.WriteLine($"Знайдено: {found.Length}");
                    break;
                }
            case "3":
                {
                    Patient[] adults = clinic.Patients.GetAll().Adults().ToArray();
                    foreach (Patient p in adults) Console.WriteLine(p);
                    Console.WriteLine($"Повнолітніх: {adults.Length}");
                    break;
                }
            case "4":
                {
                    Doctor[] busy = clinic.Doctors.GetAll()
                        .WithAppointments(clinic.Appointments.GetAll())
                        .ToArray();
                    foreach (Doctor d in busy) Console.WriteLine(d);
                    Console.WriteLine($"Лікарів із записами: {busy.Length}");
                    break;
                }
            case "5":
                {
                    IEnumerable<Appointment> urgentUpcoming = new AppointmentFilter()
                        .Add(a => a is UrgentAppointment)
                        .And(a => a.IsUpcoming)
                        .Apply(clinic.Appointments.GetAll());
                    foreach (Appointment a in urgentUpcoming) Console.WriteLine(a);
                    break;
                }
            case "6":
                {
                    IEnumerable<Appointment> urgentOrOverdue = new AppointmentFilter()
                        .Add(a => a is UrgentAppointment)
                        .Or(a => a.ScheduledAt < DateTime.Now && !a.IsCancelled && !a.IsPaid)
                        .Apply(clinic.Appointments.GetAll());
                    foreach (Appointment a in urgentOrOverdue) Console.WriteLine(a);
                    break;
                }
            case "7":
                {
                    Action<Appointment> print = a => Console.WriteLine(a);
                    Action<Appointment> log = a => clinic.Logger.LogInfo($"Фільтри: оброблено запис #{a.Id} — {a.GetDescription()}");

                    new AppointmentProcessor()
                        .Combine(print, log)
                        .Execute(clinic.Appointments.GetAll());

                    Console.WriteLine("Дії виконано для всіх записів (запис у лог — clinic.log).");
                    break;
                }
            case "8":
                {
                    clinic.Pipeline.Reset();

                    int count = clinic.Pipeline
                        .Filter(a => !a.IsPaid)
                        .Filter(a => a.IsUpcoming)
                        .Then(a => Console.WriteLine(a))
                        .Execute(clinic.Appointments.GetAll());

                    Console.WriteLine($"Оброблено: {count} записів.");
                    break;
                }
        }
    }
}

static decimal ReadDecimal(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string? raw = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(raw)) return 0m;

        if (decimal.TryParse(raw.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
        {
            return value;
        }

        Console.WriteLine("Це не число, спробуйте ще раз.");
    }
}

static void RunPatientMenu(Clinic clinic)
{
    PatientManager manager = clinic.Patients;

    while (true)
    {
        Console.WriteLine("\n--- Меню «Пацієнти» ---");
        Console.WriteLine("1. Показати всіх");
        Console.WriteLine("2. Додати пацієнта");
        Console.WriteLine("3. Пошук за ім'ям");
        Console.WriteLine("4. Видалити за ID");
        Console.WriteLine("5. Статистика");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                manager.DisplayAll();
                break;
            case "2":
                Console.Write("Ім'я: ");
                string fn = Console.ReadLine() ?? "";
                Console.Write("Прізвище: ");
                string ln = Console.ReadLine() ?? "";
                Console.Write("Номер телефону (10 цифр): ");
                string phone = Console.ReadLine() ?? "";
                Console.WriteLine("Оберіть групу крові (0 - Unknown, 1 - APositive, 2 - ANegative, 3 - BPositive, 4 - BNegative, 5 - ABPositive, 6 - ABNegative, 7 - OPositive, 8 - ONegative): ");
                Console.Write("Номер: ");
                int.TryParse(Console.ReadLine(), out int btIndex);
                BloodType bt = (BloodType)btIndex;

                try
                {
                    Patient newPatient = new Patient(fn, ln, DateTime.Today.AddYears(-20), bt, phone);
                    manager.Add(newPatient);
                    Console.WriteLine("Пацієнта успішно додано!");
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка у межах даних: {ex.Message}");
                }
                catch (ArgumentException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка введення: {ex.Message}");
                }
                catch (Exception ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Несподівана помилка: {ex.Message}");
                }
                break;
            case "3":
                Console.Write("Пошуковий запит: ");
                string q = Console.ReadLine() ?? "";
                var res = manager.FindByName(q);
                if (res.Length == 0) Console.WriteLine("Нікого не знайдено.");
                else foreach (var p in res) Console.WriteLine(p);
                break;
            case "4":
                Console.Write("ID для видалення: ");
                if (int.TryParse(Console.ReadLine(), out int id))
                {
                    if (manager.Remove(id)) Console.WriteLine("Видалено.");
                    else Console.WriteLine("Не знайдено.");
                }
                break;
            case "5":
                manager.DisplayStats();
                break;
        }
    }
}

static void RunDoctorMenu(Clinic clinic)
{
    DoctorManager manager = clinic.Doctors;

    while (true)
    {
        Console.WriteLine("\n--- Меню «Лікарі» ---");
        Console.WriteLine("1. Показати всіх");
        Console.WriteLine("2. Пошук за спеціальністю");
        Console.WriteLine("3. Додати лікаря");
        Console.WriteLine("4. Статистика");
        Console.WriteLine("5. Вільні години лікаря");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                manager.DisplayAll();
                break;
            case "2":
                Console.Write("Спеціальність для пошуку: ");
                string spec = Console.ReadLine() ?? "";
                var docs = manager.FindBySpeciality(spec);
                if (docs.Length == 0) Console.WriteLine("Лікарів не знайдено.");
                else foreach (var d in docs) Console.WriteLine(d);
                break;
            case "3":
                Console.Write("Ім'я: ");
                string dfn = Console.ReadLine() ?? "";
                Console.Write("Прізвище: ");
                string dln = Console.ReadLine() ?? "";
                Console.Write("Номер ліцензії: ");
                string lic = Console.ReadLine() ?? "";
                Console.Write("Телефон (10 цифр): ");
                string dphone = Console.ReadLine() ?? "";
                Console.WriteLine("Оберіть спеціальність (0 - General, 1 - Cardiology, 2 - Neurology, 3 - Pediatrics, 4 - Surgery, 5 - Orthopedics, 6 - Dermatology, 7 - Emergency): ");
                Console.Write("Номер: ");
                int.TryParse(Console.ReadLine(), out int specIdx);
                Speciality newSpec = (Speciality)specIdx;

                Console.Write("Година початку роботи (0-23): ");
                int.TryParse(Console.ReadLine(), out int startH);
                Console.Write("Година завершення роботи (1-24): ");
                int.TryParse(Console.ReadLine(), out int endH);

                try
                {
                    WorkSchedule schedule = new WorkSchedule(startH, endH);
                    Doctor newDoctor = new Doctor(dfn, dln, newSpec, lic, dphone);
                    newDoctor.Schedule = schedule;
                    manager.Add(newDoctor);
                    clinic.Logger.LogInfo($"Додано лікаря #{newDoctor.Id}: {newDoctor.FullName}");
                    Console.WriteLine("Лікаря успішно додано!");
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка діапазону: {ex.Message}");
                }
                catch (ArgumentException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка введення: {ex.Message}");
                }
                catch (Exception ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Несподівана помилка: {ex.Message}");
                }
                break;
            case "4":
                manager.DisplayStats();
                break;
            case "5":
                Console.Write("ID лікаря: ");
                if (!int.TryParse(Console.ReadLine(), out int docId))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }
                Doctor? doc = manager.FindById(docId);
                if (doc == null)
                {
                    Console.WriteLine("Лікаря не знайдено.");
                    break;
                }
                Console.Write("Дата (dd.MM.yyyy): ");
                if (!DateTime.TryParseExact(Console.ReadLine(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                {
                    Console.WriteLine("Помилка: некоректний формат дати.");
                    break;
                }
                Console.Write("Скільки слотів: ");
                if (!int.TryParse(Console.ReadLine(), out int slotsCount))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }

                ISchedulable s = doc;
                try
                {
                    DateTime[] slots = s.GetAvailableSlots(date, slotsCount);
                    foreach (var slot in slots)
                    {
                        Console.WriteLine(slot.ToString("HH:mm"));
                    }
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка: {ex.Message}");
                }
                break;
        }
    }
}

static void RunAppointmentMenu(Clinic clinic)
{
    AppointmentManager appManager = clinic.Appointments;
    PatientManager pManager = clinic.Patients;
    DoctorManager dManager = clinic.Doctors;

    while (true)
    {
        Console.WriteLine("\n--- Меню «Записи» ---");
        Console.WriteLine("1. Майбутні записи");
        Console.WriteLine("2. Записи на сьогодні");
        Console.WriteLine("3. Створити запис");
        Console.WriteLine("4. Скасувати запис");
        Console.WriteLine("5. Завершити запис");
        Console.WriteLine("8. Скасувати всі записи пацієнта");
        Console.WriteLine("9. За типом прийому");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                appManager.DisplayList(appManager.GetUpcoming());
                break;
            case "2":
                appManager.DisplayList(appManager.GetByDate(DateTime.Today));
                break;
            case "3":
                Console.WriteLine("\nСписок пацієнтів:");
                pManager.DisplayAll();
                Console.Write("ID пацієнта: ");
                int.TryParse(Console.ReadLine(), out int pId);

                Console.WriteLine("\nСписок лікарів:");
                dManager.DisplayAll();
                Console.Write("ID лікаря: ");
                int.TryParse(Console.ReadLine(), out int dId);

                Console.Write("Година прийому сьогодні (0-23): ");
                int.TryParse(Console.ReadLine(), out int h);

                Console.Write("Тривалість у хвилинах (наприклад 30): ");
                int.TryParse(Console.ReadLine(), out int duration);

                try
                {
                    if (appManager.Book(pId, dId, DateTime.Today.AddHours(h), duration))
                    {
                        Console.WriteLine("Запис успішно створено!");
                    }
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка часу або тривалості: {ex.Message}");
                }
                catch (ArgumentException ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Помилка даних запису: {ex.Message}");
                }
                catch (Exception ex)
                {
                    clinic.Logger.LogWarning(ex.Message);
                    Console.WriteLine($"Несподівана помилка: {ex.Message}");
                }
                break;
            case "4":
                Console.Write("ID запису для скасування: ");
                if (int.TryParse(Console.ReadLine(), out int appId))
                {
                    Console.Write("Причина: ");
                    string reason = Console.ReadLine() ?? "";
                    if (appManager.Cancel(appId, reason))
                    {
                        Console.WriteLine("Запис успішно скасовано.");
                    }
                    else
                    {
                        Console.WriteLine("Не вдалося скасувати запис.");
                    }
                }
                break;
            case "5":
                Console.Write("ID запису для завершення: ");
                if (int.TryParse(Console.ReadLine(), out int compId))
                {
                    if (appManager.Complete(compId))
                    {
                        Console.WriteLine("Запис завершено.");
                    }
                    else
                    {
                        Console.WriteLine("Не вдалося завершити запис.");
                    }
                }
                break;
            case "8":
                Console.Write("ID пацієнта: ");
                if (!int.TryParse(Console.ReadLine(), out int patId))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }
                Console.Write("Причина (Enter – без причини): ");
                string reason8 = Console.ReadLine() ?? "";

                Appointment[] patApps = appManager.GetByPatient(patId);
                int cancelled = appManager.CancelAll(patApps, reason8);
                Console.WriteLine($"Скасовано записів: {cancelled}");
                break;
            case "9":
                Console.WriteLine("1. Термінові");
                Console.WriteLine("2. Консультації спеціаліста");
                Console.WriteLine("3. Звичайні");
                Console.Write("Оберіть тип: ");
                string typeChoice = Console.ReadLine() ?? "";

                if (typeChoice == "1")
                {
                    Appointment[] urgent = appManager.GetUrgent();
                    appManager.DisplayList(urgent);
                }
                else if (typeChoice == "2")
                {
                    Appointment[] specialist = appManager.GetSpecialist();
                    appManager.DisplayList(specialist);
                }
                else if (typeChoice == "3")
                {
                    Appointment[] regular = appManager.GetRegular();
                    appManager.DisplayList(regular);
                }
                else
                {
                    Console.WriteLine("Невірний вибір.");
                }
                break;
        }
    }
}

static void RunBillingMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n--- Меню «Рахунки» ---");
        Console.WriteLine("1. Борги пацієнта");
        Console.WriteLine("2. Всі неоплачені записи");
        Console.WriteLine("3. Оплатити запис");
        Console.WriteLine("4. Загальний борг клініки");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                Console.Write("ID пацієнта: ");
                if (int.TryParse(Console.ReadLine(), out int pId))
                {
                    IPayable[] unpaid = clinic.Billing.GetUnpaidByPatient(pId);
                    clinic.Billing.DisplayUnpaid(unpaid);
                    Console.WriteLine($"Борг: {clinic.Billing.GetPatientDebt(pId).ToString("F2")} грн");
                }
                break;
            case "2":
                clinic.Billing.DisplayUnpaid(clinic.Billing.GetAllUnpaid());
                break;
            case "3":
                Console.Write("ID запису для оплати: ");
                if (int.TryParse(Console.ReadLine(), out int appId))
                {
                    if (clinic.Billing.PayAppointment(appId))
                    {
                        Console.WriteLine("Запис оплачено.");
                    }
                    else
                    {
                        Console.WriteLine("Не вдалося оплатити: запис не знайдено, вже оплачено або скасовано.");
                    }
                }
                break;
            case "4":
                Console.WriteLine($"Загальний борг по клініці: {clinic.Billing.GetTotalDebt().ToString("F2")} грн");
                break;
        }
    }
}

static void RunMedicalRecordsMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n--- Меню «Медична картка» ---");
        Console.WriteLine("1. Картка пацієнта (зведення)");
        Console.WriteLine("2. Усі записи пацієнта");
        Console.WriteLine("3. Додати діагноз");
        Console.WriteLine("4. Додати аналіз");
        Console.WriteLine("5. Додати рецепт");
        Console.WriteLine("6. Записи лікаря");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                Console.Write("ID пацієнта: ");
                if (int.TryParse(Console.ReadLine(), out int id1))
                {
                    clinic.MedicalRecords.DisplayPatientSummary(id1);
                }
                else
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                break;

            case "2":
                Console.Write("ID пацієнта: ");
                if (int.TryParse(Console.ReadLine(), out int id2))
                {
                    MedicalRecord[] recs = clinic.MedicalRecords.GetByPatient(id2);
                    clinic.MedicalRecords.DisplayList(recs);
                }
                else
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                break;

            case "3":
                AddDiagnosis(clinic);
                break;

            case "4":
                AddLabResult(clinic);
                break;

            case "5":
                AddPrescription(clinic);
                break;

            case "6":
                Console.Write("ID лікаря: ");
                if (int.TryParse(Console.ReadLine(), out int id6))
                {
                    MedicalRecord[] recs = clinic.MedicalRecords.GetByDoctor(id6);
                    clinic.MedicalRecords.DisplayList(recs);
                }
                else
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                break;
        }
    }
}

static void AddDiagnosis(Clinic clinic)
{
    Console.Write("ID пацієнта: ");
    if (!int.TryParse(Console.ReadLine(), out int pId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Patients.FindById(pId) == null)
    {
        Console.WriteLine($"Пацієнта #{pId} не знайдено.");
        return;
    }

    Console.Write("ID лікаря: ");
    if (!int.TryParse(Console.ReadLine(), out int dId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Doctors.FindById(dId) == null)
    {
        Console.WriteLine($"Лікаря #{dId} не знайдено.");
        return;
    }

    Console.Write("Код діагнозу (напр. J06.9): ");
    string code = Console.ReadLine() ?? "";

    Console.Write("Опис: ");
    string desc = Console.ReadLine() ?? "";

    Console.Write("Хронічне? (1=так, 0=ні): ");
    int.TryParse(Console.ReadLine(), out int chronicInt);
    bool isChronic = chronicInt == 1;

    try
    {
        Diagnosis d = new Diagnosis(pId, dId, DateTime.Today, code, desc, isChronic);
        clinic.MedicalRecords.Add(d);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
}

static void AddLabResult(Clinic clinic)
{
    Console.Write("ID пацієнта: ");
    if (!int.TryParse(Console.ReadLine(), out int pId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Patients.FindById(pId) == null)
    {
        Console.WriteLine($"Пацієнта #{pId} не знайдено.");
        return;
    }

    Console.Write("ID лікаря: ");
    if (!int.TryParse(Console.ReadLine(), out int dId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Doctors.FindById(dId) == null)
    {
        Console.WriteLine($"Лікаря #{dId} не знайдено.");
        return;
    }

    Console.Write("Назва аналізу: ");
    string testName = Console.ReadLine() ?? "";

    Console.Write("Значення (число з крапкою): ");
    string valueStr = Console.ReadLine() ?? "";
    if (!double.TryParse(valueStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
    {
        Console.WriteLine("Помилка: некоректне число. Використовуйте крапку: 6.2");
        return;
    }

    Console.Write("Одиниці виміру: ");
    string unit = Console.ReadLine() ?? "";

    Console.Write("Норма (напр. 4.0-9.0): ");
    string refRange = Console.ReadLine() ?? "";

    Console.Write("В нормі? (1=так, 0=ні): ");
    int.TryParse(Console.ReadLine(), out int normalInt);
    bool isNormal = normalInt == 1;

    try
    {
        LabResult lr = new LabResult(pId, dId, DateTime.Today, testName, value, unit, refRange, isNormal);
        clinic.MedicalRecords.Add(lr);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
}

static void AddPrescription(Clinic clinic)
{
    Console.Write("ID пацієнта: ");
    if (!int.TryParse(Console.ReadLine(), out int pId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Patients.FindById(pId) == null)
    {
        Console.WriteLine($"Пацієнта #{pId} не знайдено.");
        return;
    }

    Console.Write("ID лікаря: ");
    if (!int.TryParse(Console.ReadLine(), out int dId))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }
    if (clinic.Doctors.FindById(dId) == null)
    {
        Console.WriteLine($"Лікаря #{dId} не знайдено.");
        return;
    }

    Console.Write("Препарат: ");
    string med = Console.ReadLine() ?? "";

    Console.Write("Дозування (напр. 10 мг): ");
    string dosage = Console.ReadLine() ?? "";

    Console.Write("Кількість днів: ");
    if (!int.TryParse(Console.ReadLine(), out int days))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }

    Console.Write("Інструкція (Enter — пропустити): ");
    string instructions = Console.ReadLine() ?? "";

    try
    {
        Prescription p = new Prescription(pId, dId, DateTime.Today, med, dosage, days, instructions);
        clinic.MedicalRecords.Add(p);
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
    }
}

static void WaitingRoomMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n--- Меню «Черга» ---");
        Console.WriteLine("1. Додати пацієнта до черги");
        Console.WriteLine("2. Прийняти першого");
        Console.WriteLine("3. Хто перший?");
        Console.WriteLine("4. Переглянути всю чергу");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                Console.Write("ID пацієнта: ");
                if (int.TryParse(Console.ReadLine(), out int pId))
                {
                    Patient? p = clinic.Patients.FindById(pId);
                    if (p != null)
                    {
                        clinic.WaitingRoom.Enqueue(p);
                        Console.WriteLine($"Пацієнта {p.FullName} додано до черги.");
                    }
                    else
                    {
                        Console.WriteLine("Пацієнта не знайдено.");
                    }
                }
                break;

            case "2":
                try
                {
                    Patient first = clinic.WaitingRoom.Dequeue();
                    Console.WriteLine($"Прийнято: {first.FullName}. У черзі лишилось: {clinic.WaitingRoom.Count}");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Помилка: {ex.Message}");
                }
                break;

            case "3":
                try
                {
                    Patient first = clinic.WaitingRoom.Peek();
                    Console.WriteLine($"Перший у черзі: {first.FullName}");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Помилка: {ex.Message}");
                }
                break;

            case "4":
                Patient[] queueArr = clinic.WaitingRoom.ToArray();
                if (queueArr.Length == 0)
                {
                    Console.WriteLine("Черга порожня.");
                }
                else
                {
                    Console.WriteLine("Черга:");
                    for (int i = 0; i < queueArr.Length; i++)
                    {
                        Console.WriteLine($"{i + 1}. {queueArr[i].FullName}");
                    }
                }
                break;
        }
    }
}

static List<DoctorStats> CollectDoctorStats(Clinic clinic)
{
    List<DoctorStats> list = new List<DoctorStats>();
    foreach (var stat in clinic.Analytics.ComputeDoctorStats())
    {
        list.Add(stat);
    }
    return list;
}

static List<PatientStats> CollectPatientStats(Clinic clinic)
{
    List<PatientStats> list = new List<PatientStats>();
    foreach (var stat in clinic.Analytics.ComputePatientStats())
    {
        list.Add(stat);
    }
    return list;
}

static void AnalyticsMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n--- Меню «Аналітика» ---");
        Console.WriteLine("1. Лікарі за навантаженням");
        Console.WriteLine("2. Лікарі за виручкою");
        Console.WriteLine("3. Лікарі за іменем");
        Console.WriteLine("4. Пацієнти за кількістю візитів");
        Console.WriteLine("5. Пацієнти за витратами");
        Console.WriteLine("0. Назад");
        Console.Write("Ваш вибір: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                List<DoctorStats> byWorkload = CollectDoctorStats(clinic);
                byWorkload.Sort();
                foreach (var s in byWorkload) Console.WriteLine(s);
                break;

            case "2":
                List<DoctorStats> byRevenue = CollectDoctorStats(clinic);
                byRevenue.Sort(new DoctorStatsByRevenue());
                foreach (var s in byRevenue) Console.WriteLine(s);
                break;

            case "3":
                List<DoctorStats> byName = CollectDoctorStats(clinic);
                byName.Sort(new DoctorStatsByName());
                foreach (var s in byName) Console.WriteLine(s);
                break;

            case "4":
                List<PatientStats> byVisits = CollectPatientStats(clinic);
                byVisits.Sort();
                foreach (var s in byVisits) Console.WriteLine(s);
                break;

            case "5":
                List<PatientStats> bySpent = CollectPatientStats(clinic);
                bySpent.Sort(new PatientStatsBySpent());
                foreach (var s in bySpent) Console.WriteLine(s);
                break;
        }
    }
}

static void ReportsMenu(Clinic clinic)
{
    ReportManager reports = clinic.Reports;

    while (true)
    {
        Console.WriteLine("\n── Звіти ───────────────────────");
        Console.WriteLine("1. Спеціальності");
        Console.WriteLine("2. Найзавантаженіший лікар");
        Console.WriteLine("3. Пацієнти з кількома візитами");
        Console.WriteLine("4. Топ-3 лікарів за виручкою");
        Console.WriteLine("5. Чи є термінові записи");
        Console.WriteLine("6. Активні спеціальності");
        Console.WriteLine("7. Виручка по місяцях");
        Console.WriteLine("0. Назад");
        Console.Write("Оберіть: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                foreach (SpecialityReport report in reports.GetSpecialityStats())
                {
                    Console.WriteLine(report);
                }
                break;

            case "2":
                string? busiest = reports.FindBusiestDoctorName();
                if (busiest == null)
                {
                    Console.WriteLine("Немає лікарів.");
                }
                else
                {
                    Console.WriteLine(busiest);
                }
                break;

            case "3":
                Console.Write("Мінімальна кількість візитів: ");
                if (!int.TryParse(Console.ReadLine(), out int minVisits))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }

                bool anyPatient = false;
                foreach (string name in reports.GetPatientsWithMultipleVisits(minVisits))
                {
                    Console.WriteLine(name);
                    anyPatient = true;
                }
                if (!anyPatient)
                {
                    Console.WriteLine("Пацієнтів не знайдено.");
                }
                break;

            case "4":
                int place = 1;
                foreach (DoctorStats stat in reports.GetTopEarners(3))
                {
                    Console.WriteLine($"{place}. {stat.FullName} — {stat.TotalRevenue:F2} грн");
                    place++;
                }
                if (place == 1)
                {
                    Console.WriteLine("Немає лікарів.");
                }
                break;

            case "5":
                Console.WriteLine(reports.HasAnyUrgentAppointments() ? "Так" : "Ні");
                break;

            case "6":
                bool anySpeciality = false;
                foreach (Speciality speciality in reports.GetActiveSpecialities())
                {
                    Console.WriteLine(ClinicFormatter.FormatSpeciality(speciality));
                    anySpeciality = true;
                }
                if (!anySpeciality)
                {
                    Console.WriteLine("Немає лікарів.");
                }
                break;

            case "7":
                bool anyMonth = false;
                foreach ((int Year, int Month, decimal Total) month in reports.GetMonthlyRevenue())
                {
                    Console.WriteLine($"{month.Year}/{month.Month:D2} — {month.Total:F2} грн");
                    anyMonth = true;
                }
                if (!anyMonth)
                {
                    Console.WriteLine("Немає записів.");
                }
                break;
        }
    }
}

static void RunTreatmentPlanMenu(Clinic clinic)
{
    TreatmentPlanManager manager = clinic.TreatmentPlans;

    while (true)
    {
        Console.WriteLine("\n── Плани лікування ────────────────────");
        Console.WriteLine("1. Показати всі плани");
        Console.WriteLine("2. Додати план лікування");
        Console.WriteLine("3. Плани пацієнта");
        Console.WriteLine("4. Активувати план");
        Console.WriteLine("5. Завершити план");
        Console.WriteLine("6. Скасувати план");
        Console.WriteLine("7. Інформація про тип TreatmentPlan");
        Console.WriteLine("0. Назад");
        Console.Write("Оберіть: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                manager.DisplayAll();
                break;

            case "2":
                TreatmentPlan plan = FormBuilder.Build<TreatmentPlan>();
                manager.Add(plan);
                break;

            case "3":
                Console.Write("ID пацієнта: ");
                if (!int.TryParse(Console.ReadLine(), out int patientId))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }
                manager.DisplayList(manager.GetByPatient(patientId));
                break;

            case "4":
                PlanTransition(manager, "activate");
                break;

            case "5":
                PlanTransition(manager, "complete");
                break;

            case "6":
                PlanTransition(manager, "cancel");
                break;

            case "7":
                ModelValidator.PrintInfo(typeof(TreatmentPlan));
                break;
        }
    }
}

static void PlanTransition(TreatmentPlanManager manager, string action)
{
    Console.Write("ID плану: ");
    if (!int.TryParse(Console.ReadLine(), out int id))
    {
        Console.WriteLine("Помилка: введіть ціле число.");
        return;
    }

    TreatmentPlan? plan = manager.GetById(id);
    if (plan == null)
    {
        Console.WriteLine("План не знайдено.");
        return;
    }

    bool moved;
    if (action == "activate") moved = plan.Activate();
    else if (action == "complete") moved = manager.Complete(id);
    else moved = plan.Cancel();

    if (moved)
        Console.WriteLine($"Готово. Новий статус: {plan.Status}");
    else
        Console.WriteLine("Перехід неможливий для поточного статусу.");
}

static void RunFilesMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n── Файли ────────────────────");
        Console.WriteLine("1. Останні рядки лога");
        Console.WriteLine("2. Очистити лог");
        Console.WriteLine("3. Експортувати всі звіти");
        Console.WriteLine("4. Імпорт пацієнтів з CSV");
        Console.WriteLine("0. Назад");
        Console.Write("Оберіть: ");

        string? choice = Console.ReadLine();
        if (choice == "0" || string.IsNullOrEmpty(choice)) break;

        switch (choice)
        {
            case "1":
                Console.Write("Скільки останніх рядків: ");
                if (!int.TryParse(Console.ReadLine(), out int n))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                    break;
                }
                string[] logLines = clinic.Logger.GetLastLines(n);
                if (logLines.Length == 0)
                {
                    Console.WriteLine("Лог порожній або файл не знайдено.");
                }
                else
                {
                    for (int i = 0; i < logLines.Length; i++) Console.WriteLine(logLines[i]);
                }
                break;

            case "2":
                clinic.Logger.Clear();
                Console.WriteLine("Лог очищено.");
                break;
            case "3":
                string[] paths = clinic.Exporter.ExportAll();
                Console.WriteLine("Створено файли:");
                for (int i = 0; i < paths.Length; i++) Console.WriteLine($"  {paths[i]}");
                break;
            case "4":
                Console.Write("Шлях до CSV-файлу: ");
                string csvPath = Console.ReadLine() ?? "";
                ImportResult importResult = CsvImporter.ImportPatients(clinic, csvPath);
                importResult.Print();
                break;
        }
    }
}
