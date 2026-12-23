using Azure.Core;
using Collini.GestioneInterventi.Application.Customers.DTOs;
using Collini.GestioneInterventi.Application.Customers.Services;
using Collini.GestioneInterventi.Application.Jobs.DTOs;
using Collini.GestioneInterventi.Application.Jobs.Services;
using Collini.GestioneInterventi.Application.Security;
using Collini.GestioneInterventi.Application.Security.DTOs;
using Collini.GestioneInterventi.Domain.Docs;
using Collini.GestioneInterventi.Domain.Registry;
using Collini.GestioneInterventi.Framework.Extensions;
using Collini.GestioneInterventi.WebApi.Auth;
using Collini.GestioneInterventi.WebApi.Models.Security;
using Kendo.Mvc;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Collini.GestioneInterventi.WebApi.Controllers;

[RequireUser]
public class JobsController : ColliniApiController
{
    private readonly IJobService jobsService;

    public JobsController(IJobService jobsService)
    {
        this.jobsService = jobsService;
    }

    [HttpGet("jobs-search")]
    public async Task<DataSourceResult> GetJobsSearch([DataSourceRequest] DataSourceRequest request)
    {
        // con un ordinamento scelto dall'utente serve un criterio finale per avere pagine stabili
        if (request.Sorts is { Count: > 0 })
        {
            // a parità di valore si mantiene l'ordinamento di default della ricerca
            request.Sorts.Add(new SortDescriptor("JobDate", ListSortDirection.Descending));
            request.Sorts.Add(new SortDescriptor("Customer.CompanyName", ListSortDirection.Ascending));
            request.Sorts.Add(new SortDescriptor("Customer.Surname", ListSortDirection.Ascending));
            AddIdSort(request);
        }
        return await jobsService.GetJobsSearch().ToDataSourceResultAsync(request);
    }

    [HttpGet("jobs-acceptance")]
    public Task<DataSourceResult> GetJobsAcceptance([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Acceptance, request);
    }

    [HttpGet("job-activities/{id}")]
    public async Task<JobActivitiesDto> GetJobsActivities(long id)
    {
        JobActivitiesDto jobActivities = await jobsService.GetJobActivities(id);
        return jobActivities;
    }

    [HttpGet("jobs-active")]
    public Task<DataSourceResult> GetJobsActive([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Active, request);
    }

    [HttpGet("jobs-desk")]
    public Task<DataSourceResult> GetJobsDesk([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Desk, request);
    }

    [HttpGet("jobs-completed")]
    public Task<DataSourceResult> GetJobsCompleted([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Completed, request);
    }

    [HttpGet("jobs-billing")]
    public Task<DataSourceResult> GetJobsBilling([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Billing, request);
    }

    [HttpGet("jobs-paid")]
    public Task<DataSourceResult> GetJobsPaid([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Paid, request);
    }

    [HttpGet("jobs-suspended")]
    public Task<DataSourceResult> GetJobsSuspendedd([DataSourceRequest] DataSourceRequest request)
    {
        return ReadJobGrid(JobGrid.Suspended, request);
    }

    [HttpGet("job-counters")]
    public async Task<JobCountersDto> GetJobCounters()
    {
        JobCountersDto jobCounters = await jobsService.GetJobCounters();
        return jobCounters;
    }

    [HttpGet("operators")]
    public async Task<List<JobOperatorDto>> GetOperators()
    {
        var jobOperators = await jobsService.GetOperators();
        return jobOperators.ToList();
    }

    [HttpGet("job-customers")]
    public async Task<List<ContactReadModel>> GetJobCustomers()
    {
       var jobCustomers = await jobsService.GetJobCustomers();
       return jobCustomers.ToList();
    }

    [HttpGet("job-customers-lookup")]
    public async Task<List<ContactReadModel>> LookupJobCustomers([FromQuery] string? text = null, [FromQuery] long? id = null)
    {
        var customers = await jobsService.LookupJobCustomers(text, id);
        return customers.ToList();
    }

    [HttpGet("jobs-lookup")]
    public async Task<List<JobReadModel>> LookupJobs([FromQuery] string? text = null, [FromQuery] long? id = null)
    {
        var jobs = await jobsService.LookupJobs(text, id);
        return jobs.ToList();
    }

    [HttpGet("job-suppliers")]
    public async Task<List<ContactReadModel>> GetJobSuppliers()
    {
        var jobSuppliers = await jobsService.GetJobSuppliers();
        return jobSuppliers.ToList();
    }

    [HttpGet("job-sources")]
    public async Task<List<JobSourceDto>> GetJobSources()
    {
        var jobSources = await jobsService.GetJobSources();
        return jobSources.ToList();
    }

    [HttpGet("job-product-types")]
    public async Task<List<ProductTypeDto>> GetJobProductTypes()
    {
        var jobProductTypes = await jobsService.GetJobProductTypes();
        return jobProductTypes.ToList();
    }

    [HttpGet("job-detail/{id}")]
    public async Task<JobDetailReadModel> GetJobDetail(long id)
    {
        var job = await jobsService.GetJobDetail(id);
        return job;
    }

    [HttpPost("create-job")]
    public async Task<IActionResult> CreateJob([FromBody] JobDetailDto jobDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        
        var job = await jobsService.CreateJob(jobDto);
        return Ok(job);
    }

    [HttpPost("create-job-from-activity")]
    public async Task<IActionResult> CreateJobFromActivity([FromBody] CreateJobFromActivityDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var job = await jobsService.CreateJobFromActivity(dto);
        return Ok(job);
    }

    [HttpPut("update-job/{id}")]
    public async Task<IActionResult> UpdateJob(long id, [FromBody] JobDetailDto jobDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        await jobsService.UpdateJob(id, jobDto);
        return Ok(jobDto);
    }

    [HttpGet("all-jobs")]
    public async Task<List<JobReadModel>> getAllJobs()
    {
        var jobs = await jobsService.GetAllJobs();
        return jobs.ToList();
    }

    [HttpDelete("job/{id}")]
    public async Task<IActionResult> DeleteJob(long id)
    {
        await jobsService.DeleteJob(id);
        return Ok();
    }

    // Filtro, ordinamento e paginazione sul database; il dettaglio viene caricato solo per la pagina richiesta
    private async Task<DataSourceResult> ReadJobGrid(JobGrid grid, DataSourceRequest request)
    {
        AddIdSort(request);
        var result = await jobsService.QueryJobGrid(grid).ToDataSourceResultAsync(request);
        var ids = result.Data.Cast<JobGridRow>().Select(x => x.Id).ToList();
        result.Data = await jobsService.GetJobGridItems(grid, ids);
        return result;
    }

    private static void AddIdSort(DataSourceRequest request)
    {
        request.Sorts ??= new List<SortDescriptor>();
        request.Sorts.Add(new SortDescriptor(nameof(JobGridRow.Id), ListSortDirection.Ascending));
    }
}