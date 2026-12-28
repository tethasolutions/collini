
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Collini.GestioneInterventi.Application.Customers.DTOs;
using Collini.GestioneInterventi.Application.Jobs.DTOs;
using Collini.GestioneInterventi.Dal;
using Collini.GestioneInterventi.Domain.Docs;
using Collini.GestioneInterventi.Domain.Registry;
using Collini.GestioneInterventi.Domain.Security;
using Collini.GestioneInterventi.Framework.Exceptions;
using Collini.GestioneInterventi.Framework.Extensions;
using Collini.GestioneInterventi.Framework.Session;
using Microsoft.EntityFrameworkCore;

namespace Collini.GestioneInterventi.Application.Jobs.Services
{
    public interface IJobService
    {
        Task<IEnumerable<JobReadModel>> GetAllJobs();
        Task<JobDetailDto> UpdateJob(long id, JobDetailDto jobDto);
        Task<JobDetailDto> CreateJob(JobDetailDto jobDto);
        Task<JobDetailDto> CreateJobFromActivity(CreateJobFromActivityDto dto);
        Task DeleteJob(long id);
        Task<JobDetailReadModel> GetJobDetail(long id);
        Task<IEnumerable<ProductTypeDto>> GetJobProductTypes();
        Task<IEnumerable<JobSourceDto>> GetJobSources();
        Task<IEnumerable<ContactReadModel>> GetJobCustomers();
        Task<IEnumerable<ContactReadModel>> LookupJobCustomers(string? text, long? id);
        Task<IEnumerable<JobReadModel>> LookupJobs(string? text, long? id);
        Task<IEnumerable<ContactReadModel>> GetJobSuppliers();        
        Task<IEnumerable<JobOperatorDto>> GetOperators();
        Task<JobCountersDto> GetJobCounters();
        IQueryable<JobGridRow> QueryJobGrid(JobGrid grid);
        Task<IReadOnlyCollection<JobDetailReadModel>> GetJobGridItems(JobGrid grid, IReadOnlyList<long> ids);
        IQueryable<JobSearchReadModel> GetJobsSearch();
        Task<JobActivitiesDto> GetJobActivities(long id);
        Task<Job>  GetJob(long id);
    }

    public class JobService : IJobService
    {
        private readonly IMapper mapper;
        private readonly IRepository<Job> jobRepository;
        private readonly IRepository<ProductType> productTypeRepository;
        private readonly IRepository<JobSource> jobSourceRepository;
        private readonly IRepository<Contact> contactRepository;
        private readonly IRepository<Quotation> quotationRepository;
        private readonly IRepository<Order> orderRepository;
        private readonly IRepository<Activity> activityRepository;
        private readonly IRepository<User> userRepository;
        private readonly IRepository<Note> noteRepository;
        private readonly IRepository<NoteAttachment> noteAttachmentRepository;
        private readonly IColliniSession session;

        private readonly IColliniDbContext dbContext;

        public JobService(
            IMapper mapper,
            IRepository<Job> jobRepository,
            IRepository<ProductType> productTypeRepository,
            IColliniDbContext dbContext, IRepository<JobSource> jobSourceRepository, IRepository<User> userRepository,
            IRepository<Quotation> quotationRepository, IRepository<Order> orderRepository,
            IRepository<Activity> activityRepository, IRepository<Contact> contactRepository, IRepository<Note> noteRepository,
            IRepository<NoteAttachment> noteAttachmentRepository, IColliniSession session)
        {
            this.productTypeRepository = productTypeRepository;
            this.mapper = mapper;
            this.jobRepository = jobRepository;
            this.dbContext = dbContext;
            this.jobSourceRepository = jobSourceRepository;
            this.userRepository = userRepository;
            this.quotationRepository = quotationRepository;
            this.orderRepository = orderRepository;
            this.activityRepository = activityRepository;
            this.contactRepository = contactRepository;
            this.noteRepository = noteRepository;
            this.noteAttachmentRepository = noteAttachmentRepository;
            this.session = session;
        }

        public async Task<IEnumerable<JobReadModel>> GetAllJobs()
        {
            var jobs = await jobRepository
                .Query()
                .AsNoTracking()
                .Include(x=>x.Customer)
                .ToArrayAsync();

            return jobs.MapTo<IEnumerable<JobReadModel>>(mapper);
        }

        public async Task<JobDetailDto> UpdateJob(long id, JobDetailDto jobDto)
        {

            if (id == 0)
                throw new ColliniException("Impossibile aggiornare un job con id 0");

            var job= await jobRepository
                .Query()
                .AsNoTracking()
                //.Include(x=>x.Customer)
                //.Include(x=>x.CustomerAddress)
                //.Include(x=>x.Notes)
                //.Include(x=>x.Orders)
                //.Include(x=>x.Quotations)
                //.Include(x=>x.Source)
                //.Include(x=>x.ProductType)
                //.Include(x=>x.Activities)
                .Where(x => x.Id == id)
                .SingleOrDefaultAsync();

            if (job == null)
                throw new ColliniException($"Impossibile trovare job con id {id}");

            //se sto cambiando stato e il nuovo stato è "in fatturazione" allora sposto la data di scadenza avanti di 30 gg
            if (job.Status != jobDto.Status && jobDto.Status == JobStatus.Billing)
            {
                jobDto.ExpirationDate = DateTime.Now.AddDays(30);
            }

            jobDto.MapTo(job, mapper);
            //se ho cambiato il creatore della richiesta lo aggiorno
            if (job.CreatedById != jobDto.OperatorId) job.CreatedById = jobDto.OperatorId;
            jobRepository.Update(job);
            await dbContext.SaveChanges();

            return job.MapTo<JobDetailDto>(mapper);

        }

        public async Task<JobDetailDto> CreateJob(JobDetailDto jobDto)
        {
            if (jobDto.Id > 0)
                throw new ColliniException("Impossibile creare un nuovo job con un id già esistente");

            var job = jobDto.MapTo<Job>(mapper);
            
            // TODO MB Introdurre un campo "Data commessa" in Job, non usare il campo CreatedOn
            var year = job.JobDate.Year;
            var currentNumber = await jobRepository.Query()
                .Where(e => e.Year == year)
                .MaxAsync(e => (int?) e.Number);

            job.Year = year;
            job.Number = (currentNumber ?? 0) + 1;
            
            Note note = new Note();
            note.JobId = job.Id;
            note.Value = "Nota Richiesta";
            job.Notes.Add(note);
            await jobRepository.Insert(job);
            

           

            try
            {
                await dbContext.SaveChanges();
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
            

            return job.MapTo<JobDetailDto>(mapper);
        }

        public async Task<JobDetailDto> CreateJobFromActivity(CreateJobFromActivityDto dto)
        {
            var activity = await activityRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Job)
                .Where(x => x.Id == dto.SourceActivityId)
                .SingleOrDefaultAsync();

            if (activity?.Job == null)
                throw new NotFoundException($"Impossibile trovare l'intervento con id {dto.SourceActivityId}");

            // Permessi verificati lato backend: operatore assegnatario dell'intervento oppure amministratore
            var user = session.CurrentUser;
            if (user == null || (user.Role != Role.Administrator && user.UserId != activity.OperatorId))
                throw new UnauthorizedException();

            if (string.IsNullOrWhiteSpace(dto.Description))
                throw new ColliniException("Descrizione obbligatoria");

            var origin = activity.Job;

            var jobDto = new JobDetailDto
            {
                // Riferimento all'intervento di origine sempre presente nel testo salvato
                Description = $"<p>Segnalazione generata dall'intervento n. {origin.Number}/{origin.Year}.</p>" +
                              $"<p>Descrizione:</p>{dto.Description}",
                OperatorId = dto.OperatorId,
                JobDate = dto.JobDate,
                ExpirationDate = dto.ExpirationDate,
                // Cliente e indirizzo sempre dalla richiesta di origine: nessuna anagrafica duplicata
                CustomerId = origin.CustomerId,
                CustomerAddressId = origin.CustomerAddressId,
                SourceId = dto.SourceId,
                ProductTypeId = dto.ProductTypeId,
                Status = JobStatus.Pending
            };

            var created = await CreateJob(jobDto);

            var attachments = dto.Attachments?.Where(x => !string.IsNullOrWhiteSpace(x.FileName)).ToList();
            if (attachments is { Count: > 0 })
            {
                var note = await noteRepository
                    .Query()
                    .Where(x => x.JobId == created.Id)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync();

                if (note != null)
                {
                    await noteAttachmentRepository.Insert(attachments.Select(x => new NoteAttachment
                    {
                        NoteId = note.Id,
                        FileName = x.FileName,
                        DisplayName = x.DisplayName
                    }));
                    await dbContext.SaveChanges();
                }
            }

            return created;
        }

        public async Task<Job> GetJob(long id)
        {
            if (id == 0)
                throw new ColliniException("Impossibile recuperare un job con id 0");

            var job = await jobRepository
                .Query()
                .AsNoTracking()
                .Include(x=>x.Customer)
                .ThenInclude(x=>x.Addresses)
                .Include(x=>x.CustomerAddress)
                .Include(x=>x.Source)
                .Include(x=>x.ProductType)
                .Where(x => x.Id == id)
                .SingleOrDefaultAsync();

            if (job == null)
                throw new ColliniException($"Impossibile trovare il job con id {id}");

            return job;
        }

       

        public async Task<JobDetailReadModel> GetJobDetail(long id)
        {
            if (id == 0)
                throw new ColliniException("Impossibile recuperare un job con id 0");

            var job = await jobRepository
                .Query()
                .AsNoTracking()
                .Include(x=>x.Customer)
                .ThenInclude(x=>x.Addresses)
                .Include(x=>x.CustomerAddress)
                .Include(x=>x.Source)
                .Include(x=>x.ProductType)
                .Include(x=>x.Notes)
                .ThenInclude(x=>x.Attachments)
                .Include(x=>x.Activities)
                .Where(x => x.Id == id)
                .SingleOrDefaultAsync();

            if (job == null)
                throw new ColliniException($"Impossibile trovare il job con id {id}");

            return job.MapTo<JobDetailReadModel>(mapper);
        }

        public async Task<IEnumerable<ProductTypeDto>> GetJobProductTypes()
        {
            var productTypes = await productTypeRepository
                .Query()
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToArrayAsync();

            return productTypes.MapTo<IEnumerable<ProductTypeDto>>(mapper);
        }

        public async Task<IEnumerable<JobSourceDto>> GetJobSources()
        {
            var productTypes = await jobSourceRepository
                .Query()
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToArrayAsync();

            return productTypes.MapTo<IEnumerable<JobSourceDto>>(mapper);
        }

        public async Task<IEnumerable<ContactReadModel>> GetJobCustomers()
        {

            var customers = await contactRepository
                .Query()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Addresses)
                .Where(x => x.Type == ContactType.Customer)
                .OrderBy(x => x.CompanyName ?? x.Surname)
                .ToArrayAsync();

            return customers.MapTo<IEnumerable<ContactReadModel>>(mapper);
        }

        // Ricerca per le combo: con un testo restituisce le corrispondenze, altrimenti il solo elemento "id".
        // La stringa cercata è la stessa mostrata (e filtrata in precedenza) dal client.
        public async Task<IEnumerable<ContactReadModel>> LookupJobCustomers(string? text, long? id)
        {
            var query = contactRepository
                .Query()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Addresses)
                .Where(x => x.Type == ContactType.Customer);

            query = string.IsNullOrEmpty(text)
                ? query.Where(x => x.Id == id)
                : query.Where(x => ((x.CompanyName != null ? x.CompanyName + " " : "") +
                                    (x.Surname != null ? x.Surname + " " : "") +
                                    (x.Name ?? "")).Contains(text));

            var customers = await query
                .OrderBy(x => x.CompanyName ?? x.Surname)
                .ToArrayAsync();

            return customers.MapTo<IEnumerable<ContactReadModel>>(mapper);
        }

        public async Task<IEnumerable<JobReadModel>> LookupJobs(string? text, long? id)
        {
            var query = jobRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Customer)
                .AsQueryable();

            query = string.IsNullOrEmpty(text)
                ? query.Where(x => x.Id == id)
                : query.Where(x => (x.Number.ToString() + "/" + x.Year.ToString() + " - " +
                                    (x.Customer.CompanyName != null ? x.Customer.CompanyName + " " : "") +
                                    (x.Customer.Surname != null ? x.Customer.Surname + " " : "") +
                                    (x.Customer.Name ?? "")).Contains(text));

            var jobs = await query.ToArrayAsync();

            return jobs.MapTo<IEnumerable<JobReadModel>>(mapper);
        }

        public async Task<IEnumerable<ContactReadModel>> GetJobSuppliers()
        {

            var customers = await contactRepository
                .Query()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Addresses)
                .Where(x => x.Type == ContactType.Supplier)
                .OrderBy(x => x.CompanyName)
                .ToArrayAsync();

            return customers.MapTo<IEnumerable<ContactReadModel>>(mapper);
        }

        public async Task<IEnumerable<JobOperatorDto>> GetOperators()
        {
            var customers = await userRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.UserName != "Administrator")
                .OrderBy(x => x.Surname)
                .ToArrayAsync();

            return customers.MapTo<IEnumerable<JobOperatorDto>>(mapper);
        }

        // Commesse "in lavorazione": nessun preventivo, intervento o ordine ancora aperto.
        // Le condizioni sono valutate interamente sul database.
        private static readonly Expression<Func<Job, bool>> IsActiveJob = x =>
            x.Status == JobStatus.Working
            && !x.Quotations.Any(q => q.Status == QuotationStatus.Pending || q.Status == QuotationStatus.Sent)
            && !x.Activities.Any(a => a.Status == ActivityStatus.Planned || a.Status == ActivityStatus.MaterialReady)
            && !x.Orders.Any(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Sent)
            && x.Number != 0;

        public async Task<JobCountersDto> GetJobCounters()
        {
            var now = DateTimeOffset.Now;

            var jobs = jobRepository
                .Query()
                .AsNoTracking();

            var acceptance = jobs.Where(x => x.Status == JobStatus.Pending && x.Number != 0);
            var actives = jobs.Where(IsActiveJob);
            var desks = jobs.Where(x => x.Status == JobStatus.Desk && x.Number != 0);
            var suspended = jobs.Where(x => x.Status == JobStatus.Suspended && x.Number != 0);
            var completed = jobs.Where(x =>
                (x.Status == JobStatus.Completed || x.Status == JobStatus.Canceled) && x.Number != 0);
            var billing = jobs.Where(x => x.Status == JobStatus.Billing && x.Number != 0);

            var preventives = quotationRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.Status == QuotationStatus.Pending);

            var supplierOrders = orderRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.Status == OrderStatus.Pending);

            var interventions = activityRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.Status == ActivityStatus.Planned || x.Status == ActivityStatus.MaterialReady);

            async Task<JobCounterDto> Count<T>(IQueryable<T> active, IQueryable<T> expired)
            {
                return new JobCounterDto
                {
                    Active = await active.CountAsync(),
                    Expired = await expired.CountAsync()
                };
            }

            Task<JobCounterDto> CountJobs(IQueryable<Job> query) =>
                Count(query.Where(x => x.ExpirationDate >= now), query.Where(x => x.ExpirationDate < now));

            return new JobCountersDto
            {
                Acceptance = await CountJobs(acceptance),
                Actives = await CountJobs(actives),
                Desks = await CountJobs(desks),
                Preventives = await Count(
                    preventives.Where(x => x.ExpirationDate >= now),
                    preventives.Where(x => x.ExpirationDate < now)),
                SupplierOrders = await Count(
                    supplierOrders.Where(x => x.ExpirationDate >= now),
                    supplierOrders.Where(x => x.ExpirationDate < now)),
                Interventions = await Count(
                    interventions.Where(x => x.End >= now),
                    interventions.Where(x => x.End < now)),
                Completed = await CountJobs(completed),
                Billing = await CountJobs(billing),
                // per i sospesi il primo contatore comprende anche quelli scaduti
                Suspended = await Count(suspended, suspended.Where(x => x.ExpirationDate < now))
            };
        }



        public IQueryable<JobGridRow> QueryJobGrid(JobGrid grid)
        {
            // Per le commesse in lavorazione la colonna "Intervento" mostra la data dell'ultimo preventivo
            // o, in mancanza, dell'ultimo intervento da completare
            var includeActivities = grid != JobGrid.Active;

            return jobRepository
                .Query()
                .AsNoTracking()
                .Where(GridCondition(grid))
                // stesso effetto dell'Include del cliente: esclude le commesse con cliente eliminato
                .Where(x => !x.Customer.IsDeleted)
                .Select(x => new
                {
                    Job = x,
                    QuotationDate = includeActivities
                        ? null
                        : x.Quotations
                            .OrderByDescending(q => q.EditedOn ?? q.CreatedOn)
                            .Select(q => (DateTimeOffset?)(q.EditedOn ?? q.CreatedOn))
                            .FirstOrDefault(),
                    ToCompleteDate = includeActivities
                        ? null
                        : x.Activities
                            .Where(a => a.Status == ActivityStatus.ToComplete)
                            .OrderByDescending(a => a.EditedOn ?? a.CreatedOn)
                            .Select(a => (DateTimeOffset?)(a.EditedOn ?? a.CreatedOn))
                            .FirstOrDefault()
                })
                .Select(x => new JobGridRow
                {
                    Id = x.Job.Id,
                    JobDate = x.Job.JobDate,
                    ExpirationDate = x.Job.ExpirationDate,
                    Code = x.Job.Number.ToString() + "/" + x.Job.Year.ToString(),
                    CustomerName = x.Job.Customer.CompanyName + " " + x.Job.Customer.Surname + " " + x.Job.Customer.Name,
                    Customer = new JobGridCustomer { Telephone = x.Job.Customer.Telephone },
                    CustomerFullAddress = x.Job.CustomerAddress.StreetAddress + " - " + x.Job.CustomerAddress.City,
                    ProductType = new JobGridProductType { Name = x.Job.ProductType.Name },
                    Description = x.Job.Description,
                    ActivityStart = includeActivities
                        ? x.Job.Activities.OrderByDescending(a => a.Start).Select(a => (DateTimeOffset?)a.Start).FirstOrDefault()
                        : x.QuotationDate ?? x.ToCompleteDate,
                    Status = x.Job.Status,
                    QuotationDate = x.QuotationDate,
                    ToCompleteDate = x.ToCompleteDate
                });
        }

        public async Task<IReadOnlyCollection<JobDetailReadModel>> GetJobGridItems(JobGrid grid, IReadOnlyList<long> ids)
        {
            IQueryable<Job> query = jobRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Customer)
                .ThenInclude(x => x.Addresses)
                .Include(x => x.CustomerAddress)
                .Include(x => x.ProductType);

            if (grid != JobGrid.Active)
            {
                query = query
                    .Include(x => x.Activities)
                    .ThenInclude(x => x.Operator);
            }

            var jobs = await query
                .Where(x => ids.Contains(x.Id))
                .ToArrayAsync();

            // riporto le righe nell'ordine calcolato dalla query della griglia
            var jobsById = jobs.ToDictionary(x => x.Id);

            var items = ids
                .Where(jobsById.ContainsKey)
                .Select(id => jobsById[id].MapTo<JobDetailReadModel>(mapper))
                .ToArray();

            if (grid == JobGrid.Active)
            {
                var dates = await QueryJobGrid(grid)
                    .Where(x => ids.Contains(x.Id))
                    .Select(x => new { x.Id, x.QuotationDate, x.ToCompleteDate })
                    .ToDictionaryAsync(x => x.Id);

                foreach (var item in items)
                {
                    if (dates.TryGetValue(item.Id!.Value, out var date))
                    {
                        item.QuotationDate = date.QuotationDate;
                        item.ToCompleteDate = date.ToCompleteDate;
                    }
                }
            }

            return items;
        }

        private static Expression<Func<Job, bool>> GridCondition(JobGrid grid)
        {
            return grid switch
            {
                JobGrid.Acceptance => x => x.Status == JobStatus.Pending && x.Number != 0,
                JobGrid.Active => IsActiveJob,
                JobGrid.Desk => x => x.Status == JobStatus.Desk && x.Number != 0,
                JobGrid.Completed => x => (x.Status == JobStatus.Completed || x.Status == JobStatus.Canceled) && x.Number != 0,
                JobGrid.Billing => x => x.Status == JobStatus.Billing && x.Number != 0,
                JobGrid.Paid => x => (x.Status == JobStatus.Billed || x.Status == JobStatus.Paid || x.Status == JobStatus.Warranty) && x.Number != 0,
                JobGrid.Suspended => x => x.Status == JobStatus.Suspended && x.Number != 0,
                _ => throw new ArgumentOutOfRangeException(nameof(grid))
            };
        }

        public IQueryable<JobSearchReadModel> GetJobsSearch()
        {
            return jobRepository
                .Query()
                .AsNoTracking()
                .Where(x => (x.Number != 0))
                .OrderByDescending(x => x.JobDate)
                .ThenBy(x => x.Customer.CompanyName)
                .ThenBy(x => x.Customer.Surname)
                .ThenBy(x => x.Id)
                .Project<JobSearchReadModel>(mapper);
        }

        public async Task DeleteJob(long id)
        {
            if (id == 0)
                throw new ColliniException("Impossible eliminare la richiesta con id 0");

            var job = await jobRepository
                .Query()
                .Where(x => x.Id == id)
                .SingleOrDefaultAsync();

            if (job == null)
                throw new ColliniException($"Impossibile trovare la richiesta con id {id}");

            jobRepository.Delete(job);
            await dbContext.SaveChanges();
        }

        public async Task<JobActivitiesDto> GetJobActivities(long id)
        {
            if (id == 0)
                throw new ColliniException("Impossibile recuperare un job con id 0");

            var job = await jobRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Activities)
                .ThenInclude(x => x.Operator)
                .Where(x => x.Id == id)
                .SingleOrDefaultAsync();

            if (job == null)
                throw new ColliniException($"Impossibile trovare il job con id {id}");

            return job.MapTo<JobActivitiesDto>(mapper);
        }
    }
}
