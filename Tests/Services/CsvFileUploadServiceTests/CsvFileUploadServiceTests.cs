using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CsvFileUploadServiceTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        return mock;
    }

    private static IFormFile CreateCsvFile(string content, string fileName = "import.csv")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    [Fact]
    public async Task CsvImport_ValidFile_ImportsAllRows()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);


        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,Grocery,-42.50\n" +
                  "2026-01-16,Salary,1200.00\n";

        var file = CreateCsvFile(csv);

        var claimsPrincipal = new ClaimsPrincipal();

        var result = await service.UploadAsync(file, claimsPrincipal);

        result.Success.Should().BeTrue();
        result.Data!.TotalRows.Should().Be(2);
        result.Data.SuccessCount.Should().Be(2);
        result.Data.ErrorCount.Should().Be(0);
        result.Data.ValidTransactions.Should().HaveCount(2);
    }

    [Fact]
    public async Task CsvImport_MalformedRow_ReportsErrorWithoutCrashing()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,Grocery,-42.50\n" +
                  "2026-01-16,Broken\n" +
                  "2026-01-17,Salary,1200.00\n";

        var file = CreateCsvFile(csv);

        var claimsPrincipal = new ClaimsPrincipal();

        var result = await service.UploadAsync(file, claimsPrincipal);

        result.Success.Should().BeTrue("the file is still processable");
        result.Data!.SuccessCount.Should().Be(2, "two rows parsed correctly");
        result.Data.ErrorCount.Should().Be(1, "one malformed row");
        result.Data.Errors[0].RowNumbers.Should().Be(3, "row 3 in the file");
        result.Data.Errors[0].Errors.Should().Contain("at least 3 columns");
    }

    [Fact]
    public async Task CsvImport_EmptyFile_ReturnsEmptyResult()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n";

        var file = CreateCsvFile(csv);

        var claimsPrincipal = new ClaimsPrincipal();

        var result = await service.UploadAsync(file, claimsPrincipal);

        result.Success.Should().BeTrue();
        result.Data!.TotalRows.Should().Be(0);
        result.Data.SuccessCount.Should().Be(0);
        result.Data.ErrorCount.Should().Be(0);
    }

    [Fact]
    public async Task CsvImport_NullDescription_HandlesGracefully()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,,-42.50\n"; 

        var file = CreateCsvFile(csv);

        var claimsPrincipal = new ClaimsPrincipal();

        var result = await service.UploadAsync(file, claimsPrincipal);

        result.Success.Should().BeTrue();
        result.Data!.SuccessCount.Should().Be(0);
        result.Data.ErrorCount.Should().Be(1);
        result.Data.Errors[0].Errors.Should().Contain("Description");
    }

    [Fact]
    public async Task CsvImport_InvalidDateFormat_SkipsRow()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "not-a-date,Grocery,-42.50\n" +
                  "2026-01-16,Salary,1200.00\n";

        var file = CreateCsvFile(csv);

        var claimsPrincipal = new ClaimsPrincipal();

        var result = await service.UploadAsync(file, claimsPrincipal);

        result.Success.Should().BeTrue();
        result.Data!.SuccessCount.Should().Be(1, "one valid row");
        result.Data.ErrorCount.Should().Be(1, "one bad date");
        result.Data.Errors[0].Errors.Should().Contain("Invalid data format");
    }
}