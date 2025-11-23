using System;
using System.Collections.Generic;

// интерфейс обработки событий
public interface IEventHandler
{
    void HandleEvent(ServiceEvent e);
}

// загруженность сервиса
public enum ServiceLoad
{
    Low, Normal, High, Critical
}

// проверяемое исключение
public class OutOfPartsException : Exception
{
    public override string Message => "ошибка - на складе закончились запчасти";
}

// запись случайного сервисного события
public record ServiceEvent(string Description, int Impact);

// абстрактный сотрудник
public abstract class Worker
{
    public string Name { get; private set; }
    public int Energy { get; set; }
    public bool IsBusy { get; set; }

    protected Worker(string name)
    {
        Name = name;
        Energy = 100;
        IsBusy = false;
    }

    public abstract void Act(ServiceCenter center);

    public override string ToString()
    {
        return $"{Name} (энергия: {Energy}, занят: {(IsBusy ? "да" : "нет")})";
    }

    public override bool Equals(object obj)
    {
        if (obj is Worker other)
            return Name == other.Name;
        return false;
    }

    public override int GetHashCode() => Name.GetHashCode();
}

// механик
public class Mechanic : Worker
{
    public Mechanic(string name) : base(name) { }

    public override void Act(ServiceCenter center)
    {
        if (Energy <= 0)
        {
            Console.WriteLine($"{Name} слишком устал и не может работать");
            return;
        }

        IsBusy = true;

        if (center.PendingCars > 0)
        {
            int cars = ServiceCenter.RandomGen.Next(1, 3); // 1–2 авто
            cars = Math.Min(cars, center.PendingCars);
            center.PendingCars -= cars;
            center.RepairedCars += cars;
            Console.WriteLine($"{Name} отремонтировал {cars} авто");
        }
        else
        {
            Console.WriteLine($"{Name} ждёт новые автомобили");
        }

        // расход запчастей
        foreach (var p in center.Warehouse)
        {
            int used = ServiceCenter.RandomGen.Next(0, 2);
            if (used > 0)
            {
                p.Quantity = Math.Max(0, p.Quantity - used);
                Console.WriteLine($"{Name} использовал {used} ед. {p.Name}");
            }
        }

        Energy -= ServiceCenter.RandomGen.Next(5, 15);
        if (Energy < 0) Energy = 0;
        IsBusy = false;
    }
}

// менеджер
public class Manager : Worker
{
    public Manager(string name) : base(name) { }

    public override void Act(ServiceCenter center)
    {
        int incoming = 0;

        switch (center.CurrentLoad)
        {
            case ServiceLoad.Low:
                incoming = ServiceCenter.RandomGen.Next(1, 4);
                break;
            case ServiceLoad.Normal:
                incoming = ServiceCenter.RandomGen.Next(1, 3);
                break;
            case ServiceLoad.High:
                incoming = ServiceCenter.RandomGen.Next(0, 2);
                break;
            case ServiceLoad.Critical:
                incoming = 0;
                Console.WriteLine($"{Name} временно перестаёт принимать новые заявки из-за перегрузки");
                break;
        }

        if (incoming > 0)
        {
            center.PendingCars += incoming;
            Console.WriteLine($"{Name} принял {incoming} новых заявок");
        }

        Energy -= 5;
        if (Energy < 0) Energy = 0;
    }
}

// помощник (поддерживает персонал)
public class Assistant : Worker
{
    public Assistant(string name) : base(name) { }

    public override void Act(ServiceCenter center)
    {
        foreach (var w in center.Staff)
        {
            if (w != this && w.Energy < 80)
            {
                w.Energy += 10;
                if (w.Energy > 100) w.Energy = 100;
                Console.WriteLine($"{Name} принес кофе для {w.Name}. энергия +10");
            }
        }
        Energy -= 5;
        if (Energy < 0) Energy = 0;
    }
}

// запчасть
public class Part
{
    public string Name { get; set; }
    public int Quantity { get; set; }

    public Part(string name, int qty)
    {
        Name = name;
        Quantity = qty;
    }

    public override string ToString() => $"{Name} x{Quantity}";

    public override bool Equals(object obj)
    {
        if (obj is Part other)
            return Name == other.Name;
        return false;
    }

    public override int GetHashCode() => Name.GetHashCode();
}

// автосервис
public class ServiceCenter : IEventHandler
{
    public static Random RandomGen = new Random();

    public List<Worker> Staff { get; private set; }
    public List<Part> Warehouse { get; private set; }
    public int PendingCars { get; set; }
    public int RepairedCars { get; set; }
    public int DailyPlan { get; private set; }
    public ServiceLoad CurrentLoad { get; private set; }

    public ServiceCenter(List<Worker> staff, List<Part> warehouse, int dailyPlan)
    {
        Staff = staff;
        Warehouse = warehouse;
        DailyPlan = dailyPlan;
        PendingCars = RandomGen.Next(3, 7); // стартовая очередь
    }

    public void GenerateLoad()
    {
        if (PendingCars < 3) CurrentLoad = ServiceLoad.Low;
        else if (PendingCars < 6) CurrentLoad = ServiceLoad.Normal;
        else if (PendingCars < 10) CurrentLoad = ServiceLoad.High;
        else CurrentLoad = ServiceLoad.Critical;

        Console.WriteLine($"загруженность сервиса: {CurrentLoad}, в очереди авто: {PendingCars}");
    }

    public void HandleEvent(ServiceEvent e)
    {
        Console.WriteLine($"событие: {e.Description} (влияние: {e.Impact})");
        var target = Staff[RandomGen.Next(Staff.Count)];
        target.Energy -= e.Impact;
        if (target.Energy < 0) target.Energy = 0;

        if (RandomGen.Next(0, 10) < 3)
        {
            int extra = RandomGen.Next(1, 3);
            PendingCars += extra;
            Console.WriteLine($"из-за события приехало ещё {extra} авто без записи");
        }
    }

    public void CheckParts()
    {
        foreach (var p in Warehouse)
        {
            if (p.Quantity <= 0)
                throw new OutOfPartsException();
        }
    }

    public void ShowStatus()
    {
        Console.WriteLine("персонал:");
        foreach (var w in Staff) Console.WriteLine($"- {w}");
        Console.WriteLine("склад:");
        foreach (var p in Warehouse) Console.WriteLine($"- {p}");
        Console.WriteLine($"очередь: {PendingCars} авто, отремонтировано: {RepairedCars}/{DailyPlan}");
    }

    public bool IsFinished() => RepairedCars >= DailyPlan;
}

// точка входа
class Program
{
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var staff = new List<Worker>
        {
            new Manager("Антон"),
            new Mechanic("Игорь"),
            new Mechanic("Мария"),
            new Assistant("Олег")
        };

        var warehouse = new List<Part>
        {
            new Part("масло", 5),
            new Part("фильтры", 5),
            new Part("тормозные колодки", 5)
        };

        int dailyPlan = 10;
        var service = new ServiceCenter(staff, warehouse, dailyPlan);

        int hour = 9; // начинаем с 9 утра
        try
        {
            while (!service.IsFinished())
            {
                Console.WriteLine($"\nвремя: {hour}:00");
                service.GenerateLoad();
                service.ShowStatus();

                Console.WriteLine("\nвыберите действие");
                Console.WriteLine("1 - все сотрудники работают");
                Console.WriteLine("2 - только механики чинят машины");
                Console.WriteLine("3 - проверить склад / сделать паузу");
                Console.WriteLine("4 - следующий час (случайные события)");
                Console.WriteLine("0 - закрыть сервис и завершить день");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        foreach (var w in staff)
                            w.Act(service);
                        break;

                    case "2":
                        foreach (var w in staff)
                            if (w is Mechanic m)
                                m.Act(service);
                        break;

                    case "3":
                        Console.WriteLine("проверка склада:");
                        foreach (var p in warehouse) Console.WriteLine($"- {p}");
                        Console.WriteLine("персонал немного отдыхает");
                        foreach (var w in staff)
                        {
                            w.Energy += 5;
                            if (w.Energy > 100) w.Energy = 100;
                        }
                        break;

                    case "4":
                        hour++;
                        if (ServiceCenter.RandomGen.Next(0, 10) < 4)
                        {
                            var evt = new ServiceEvent("сложный клиент и дополнительная диагностика",
                                ServiceCenter.RandomGen.Next(5, 15));
                            service.HandleEvent(evt);
                        }

                        // потери/расходы на складе
                        foreach (var p in warehouse)
                        {
                            int lost = ServiceCenter.RandomGen.Next(0, 2);
                            if (lost > 0)
                            {
                                p.Quantity = Math.Max(0, p.Quantity - lost);
                                Console.WriteLine($"часть запчастей {p.Name} ушла на мелкие работы: -{lost}");
                            }
                        }
                        break;

                    case "0":
                        Console.WriteLine("сервис закрыт по решению администратора");
                        return;

                    default:
                        Console.WriteLine("неверный выбор");
                        break;
                }

                service.CheckParts();
            }

            Console.WriteLine("\nитог дня");
            Console.WriteLine($"статус: успешно. план выполнен, отремонтировано {service.RepairedCars} авто");
        }
        catch (OutOfPartsException ex)
        {
            Console.WriteLine("\nитог дня");
            Console.WriteLine($"статус: неуспешно — {ex.Message}");
        }

        Console.WriteLine("\nсостояние персонала:");
        foreach (var w in staff) Console.WriteLine($"- {w}");
        Console.WriteLine("остаток запчастей:");
        foreach (var p in warehouse) Console.WriteLine($"- {p}");
    }
}
