using System.Globalization;

namespace CinemaTickets.Core.Domain;

/// <summary>
/// Продаж квитків на сеанс: рядки з категоріями місць, покупець і стан продажу.
/// </summary>
public class TicketSale
{
    /// <summary>Ставка податку на додану вартість.</summary>
    private const decimal VatRate = 0.2m;

    /// <summary>Поріг суми для знижки постійному покупцю.</summary>
    private const decimal RegularDiscountThreshold = 1000m;

    /// <summary>Частка знижки постійному покупцю.</summary>
    private const decimal RegularDiscountRate = 0.10m;

    /// <summary>Поріг суми для знижки на великий продаж.</summary>
    private const decimal LargeOrderThreshold = 5000m;

    /// <summary>Частка знижки на великий продаж.</summary>
    private const decimal LargeOrderDiscountRate = 0.15m;

    /// <summary>Кількість рядків, після якої діє гуртова знижка.</summary>
    private const int BulkLineCount = 10;

    /// <summary>Сума гуртової знижки, грн.</summary>
    private const decimal BulkDiscountAmount = 100m;

    /// <summary>Межа кількості рядків у продажу (не включно).</summary>
    private const int MaxLineCount = 100;

    /// <summary>Найкоротше допустиме ім'я глядача.</summary>
    private const int MinViewerNameLength = 3;

    /// <summary>Стан «новий»: продаж створено, але не оплачено.</summary>
    private const int StatusNew = 0;

    /// <summary>Стан «оплачений».</summary>
    private const int StatusPaid = 1;

    /// <summary>Стан «використаний»: квитки погашено на сеансі.</summary>
    private const int StatusUsed = 2;

    /// <summary>Стан «скасований».</summary>
    private const int StatusCancelled = 3;

    private readonly List<SaleLine> _lines = new();

    /// <summary>
    /// Створює новий продаж квитків для глядача.
    /// </summary>
    /// <param name="id">Ідентифікатор продажу.</param>
    /// <param name="viewerName">Ім'я глядача.</param>
    /// <param name="createdAt">Момент створення продажу.</param>
    public TicketSale(string id, string viewerName, DateTimeOffset createdAt)
    {
        Id = id;
        ViewerName = viewerName;
        CreatedAt = createdAt;
    }

    /// <summary>Ідентифікатор продажу.</summary>
    public string Id { get; private set; }

    /// <summary>Ім'я глядача, що купує квитки.</summary>
    public string ViewerName { get; private set; }

    /// <summary>Поточний стан продажу: одна з констант StatusNew … StatusCancelled.</summary>
    public int Status { get; private set; }

    /// <summary>Момент створення продажу.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Шукає продаж за ідентифікатором у переданому списку.
    /// </summary>
    /// <param name="sales">Продажі, серед яких виконується пошук.</param>
    /// <param name="saleId">Ідентифікатор шуканого продажу.</param>
    /// <returns>Знайдений продаж або null, якщо продажу з таким ідентифікатором немає.</returns>
    /// <exception cref="ArgumentNullException">Список продажів не передано.</exception>
    public static TicketSale? FindById(IReadOnlyList<TicketSale> sales, string saleId)
    {
        ArgumentNullException.ThrowIfNull(sales);
        foreach (TicketSale sale in sales)
        {
            if (sale.Id == saleId)
            {
                return sale;
            }
        }

        return null;
    }

    /// <summary>
    /// Додає до продажу рядок із квитками однієї категорії місць.
    /// </summary>
    /// <param name="seatCategory">Категорія місць у залі.</param>
    /// <param name="quantity">Кількість квитків.</param>
    /// <param name="unitPrice">Ціна одного квитка, грн.</param>
    public void AddLine(string seatCategory, int quantity, decimal unitPrice)
    {
        _lines.Add(new SaleLine(seatCategory, quantity, unitPrice));
    }

    /// <summary>
    /// Обчислює суму до сплати за квитки з урахуванням знижок і податку на додану вартість.
    /// </summary>
    /// <param name="isRegularViewer">Ознака постійного глядача.</param>
    /// <returns>Сума до сплати, заокруглена до двох знаків.</returns>
    public decimal CalculateTotal(bool isRegularViewer)
    {
        decimal total = 0m;
        int lineCount = 0;
        foreach (SaleLine line in _lines)
        {
            total += line.Quantity * line.UnitPrice;
            lineCount++;
        }

        // знижки взаємовиключні: діє лише перша з підходящих
        if (isRegularViewer && total > RegularDiscountThreshold)
        {
            total *= 1m - RegularDiscountRate;
        }
        else if (total > LargeOrderThreshold)
        {
            total *= 1m - LargeOrderDiscountRate;
        }

        if (lineCount > BulkLineCount)
        {
            total -= BulkDiscountAmount;
        }

        if (total < 0m)
        {
            total = 0m;
        }

        // ПДВ нараховується на суму вже після всіх знижок
        total += total * VatRate;
        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Змінює стан продажу, якщо перехід дозволений правилами предметної області.
    /// </summary>
    /// <param name="newStatus">Цільовий стан продажу.</param>
    /// <returns>true, якщо перехід виконано; false, якщо він заборонений.</returns>
    public bool TryChangeStatus(int newStatus)
    {
        if (Status == StatusNew && newStatus == StatusPaid)
        {
            Status = StatusPaid;
            return true;
        }

        if (Status == StatusPaid && newStatus == StatusUsed)
        {
            Status = StatusUsed;
            return true;
        }

        if (Status == StatusNew && newStatus == StatusCancelled)
        {
            Status = StatusCancelled;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Перевіряє, чи заповнено продаж достатньо для оформлення.
    /// </summary>
    /// <returns>true, якщо продаж коректний; інакше false.</returns>
    public bool IsValid() => HasRequiredFields() && HasAllowedLineCount() && HasKnownStatus();

    /// <summary>
    /// Формує текстовий звіт за рядками продажу з підсумковою сумою.
    /// </summary>
    /// <returns>Багаторядковий звіт; кожен рядок завершується символом нового рядка.</returns>
    public string BuildReport()
    {
        string report = string.Empty;
        foreach (SaleLine line in _lines)
        {
            report = report + "Категорія: " + line.SeatCategory
                + "; кількість: " + line.Quantity.ToString(CultureInfo.CurrentCulture)
                + "; ціна: " + line.UnitPrice.ToString(CultureInfo.CurrentCulture)
                + "; сума: " + (line.Quantity * line.UnitPrice).ToString(CultureInfo.CurrentCulture)
                + "\n";
        }

        report = report + "Разом: "
            + CalculateTotal(false).ToString(CultureInfo.CurrentCulture) + "\n";
        return report;
    }

    private bool HasRequiredFields() =>
        !string.IsNullOrEmpty(Id)
        && ViewerName != null
        && ViewerName.Length >= MinViewerNameLength;

    private bool HasAllowedLineCount() => _lines.Count > 0 && _lines.Count < MaxLineCount;

    private bool HasKnownStatus() => Status >= StatusNew && Status <= StatusCancelled;

    // рядок продажу зберігається типізовано: розбирати рядки всередині ядра більше не треба
    private sealed record SaleLine(string SeatCategory, int Quantity, decimal UnitPrice);
}
