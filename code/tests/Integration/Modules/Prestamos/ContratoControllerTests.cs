using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Api;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Security;
using UCB_Hold.Tests.Helpers;
using static UCB_Hold.Tests.Helpers.PrestamosTestData;

namespace UCB_Hold.Tests.Integration.Modules.Prestamos;

[TestFixture]
internal class ContratoControllerTests : ServiceTest<IServiceProvider>
{
    private const string Html = "<p>Contrato de préstamo</p>";
    private readonly SensitiveDataProtector _sensitiveData = PrestamosTestHost.DataProtector();
    private int _loanId;

    protected override IServiceProvider CreateService(ApplicationDbContext db) =>
        PrestamosTestHost.Build(db, Cache, _sensitiveData);

    [SetUp]
    public async Task Seed()
    {
        await SeedCatalog(Db);
        _loanId = (await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2))).Id;
    }

    [Test]
    public async Task Create_WithoutFile_ReturnsValidationError() =>
        Errors(await Admin().Create(_loanId, null, default)).Should().Contain("Archivo HTML requerido");

    [Test]
    public async Task Create_WithTextFile_ReturnsValidationError() =>
        Errors(await Admin().Create(_loanId, File(Html, "contrato.txt", "text/plain"), default))
            .Should().Contain("El contrato debe ser un archivo HTML");

    [Test]
    public async Task Create_WithOversizedFile_ReturnsValidationError() =>
        Errors(await Admin().Create(_loanId, File(Html, length: ContractHtmlProcessor.MaxHtmlLength + 1), default))
            .Should().Contain("El contrato supera el tamaño máximo permitido");

    [Test]
    public async Task Create_StoresProtectedContractAndLinksItToTheLoan()
    {
        var result = await Admin().Create(_loanId, File(Html), default);

        Value(result).ContratoHtml.Should().Contain("Contrato de préstamo");
        var contract = await Db.Contratos.AsNoTracking().SingleAsync();
        contract.ContratoHtml.Should().NotContain("Contrato de préstamo");
        _sensitiveData.Unprotect(contract.ContratoHtml!).Should().Contain("Contrato de préstamo");
        (await Db.Prestamos.AsNoTracking().SingleAsync()).IdContrato.Should().Be(contract.Id);
        Db.AuditLogs.Should().ContainSingle(log => log.Accion == AuditAccion.RegistrarContrato.ToString()
            && log.Entidad == nameof(Prestamo));
    }

    [Test]
    public async Task Create_WhenTheLoanAlreadyHasAContract_ReturnsError()
    {
        await Admin().Create(_loanId, File(Html), default);

        Errors(await Admin().Create(_loanId, File(Html), default))
            .Should().Contain("Contrato ya existe para este préstamo");
    }

    [Test]
    public async Task Create_ForMissingLoan_ReturnsError() =>
        Errors(await Admin().Create(999, File(Html), default)).Should().Contain("Préstamo no existe");

    [Test]
    public async Task GetByPrestamoId_OwnerReadsTheDecryptedContract()
    {
        await Admin().Create(_loanId, File(Html), default);

        var result = await Controller<ContratoController>(Services, Carnet).GetByPrestamoId(_loanId, default);

        Value(result).ContratoHtml.Should().Contain("Contrato de préstamo");
    }

    [Test]
    public async Task GetByPrestamoId_AnotherStudent_ReturnsNotFound()
    {
        await Admin().Create(_loanId, File(Html), default);

        var result = await Controller<ContratoController>(Services, OtroCarnet).GetByPrestamoId(_loanId, default);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Test]
    public async Task GetByPrestamoId_WithoutContract_ReturnsError() =>
        Errors(await Admin().GetByPrestamoId(_loanId, default))
            .Should().Contain("Préstamo no encontrado o no tiene contrato");

    [Test]
    public async Task Delete_RemovesTheContractAndUnlinksTheLoan()
    {
        await Admin().Create(_loanId, File(Html), default);

        var result = await Admin().Delete(_loanId);

        result.Should().BeOfType<NoContentResult>();
        Db.Contratos.Should().BeEmpty();
        (await Db.Prestamos.AsNoTracking().SingleAsync()).IdContrato.Should().BeNull();
        Db.AuditLogs.Should().ContainSingle(log => log.Accion == AuditAccion.EliminarContrato.ToString());
    }

    [Test]
    public async Task Delete_WithoutContract_ReturnsBadRequest() =>
        (await Admin().Delete(_loanId)).Should().BeOfType<BadRequestObjectResult>();

    private IServiceProvider Services => Sut;

    private ContratoController Admin() => Controller<ContratoController>(Services, AdminCarnet, AdminRole);

    private static FormFile File(
        string content,
        string name = "contrato.html",
        string contentType = "text/html",
        long? length = null
    )
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, length ?? bytes.Length, "archivo", name)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType,
        };
    }

    private static ContratoDto Value(IActionResult result) =>
        ((Response<ContratoDto>)result.Should().BeOfType<OkObjectResult>().Subject.Value!).Value!;

    private static IEnumerable<string> Errors(IActionResult result) =>
        ((Response<object>)result.Should().BeOfType<BadRequestObjectResult>().Subject.Value!).Errors!;
}
