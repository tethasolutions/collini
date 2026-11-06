namespace Collini.GestioneInterventi.Application.Jobs.DTOs
{
    /// <summary>
    /// Richiesta di creazione di una nuova segnalazione (Job) a partire da un intervento (Activity).
    /// Cliente e indirizzo non sono accettati dal client: vengono sempre presi dalla richiesta di origine.
    /// </summary>
    public class CreateJobFromActivityDto
    {
        public long SourceActivityId { get; set; }

        /// <summary>Testo inserito dall'operatore (il riferimento all'intervento viene aggiunto dal server).</summary>
        public string? Description { get; set; }

        public long OperatorId { get; set; }
        public DateTimeOffset JobDate { get; set; }
        public DateTimeOffset ExpirationDate { get; set; }
        public long SourceId { get; set; }
        public long ProductTypeId { get; set; }

        public List<CreateJobFromActivityAttachmentDto> Attachments { get; set; } = new();
    }

    public class CreateJobFromActivityAttachmentDto
    {
        public string? FileName { get; set; }
        public string? DisplayName { get; set; }
    }
}
