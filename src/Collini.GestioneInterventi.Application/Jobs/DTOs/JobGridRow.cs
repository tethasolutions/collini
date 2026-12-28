using Collini.GestioneInterventi.Domain.Docs;

namespace Collini.GestioneInterventi.Application.Jobs.DTOs
{
    public enum JobGrid
    {
        Acceptance,
        Active,
        Desk,
        Completed,
        Billing,
        Paid,
        Suspended
    }

    /// <summary>
    /// Riga leggera usata per filtrare, ordinare e paginare le griglie commesse sul database.
    /// I nomi delle proprietà devono coincidere con i campi delle colonne di <see cref="JobDetailReadModel"/>.
    /// </summary>
    public class JobGridRow
    {
        public long Id { get; set; }
        public DateTimeOffset JobDate { get; set; }
        public DateTimeOffset ExpirationDate { get; set; }
        public string? Code { get; set; }
        public string? CustomerName { get; set; }
        public JobGridCustomer? Customer { get; set; }
        public string? CustomerFullAddress { get; set; }
        public JobGridProductType? ProductType { get; set; }
        public string? Description { get; set; }
        public DateTimeOffset? ActivityStart { get; set; }
        public JobStatus Status { get; set; }
        public DateTimeOffset? QuotationDate { get; set; }
        public DateTimeOffset? ToCompleteDate { get; set; }
    }

    public class JobGridCustomer
    {
        public string? Telephone { get; set; }
    }

    public class JobGridProductType
    {
        public string? Name { get; set; }
    }
}
