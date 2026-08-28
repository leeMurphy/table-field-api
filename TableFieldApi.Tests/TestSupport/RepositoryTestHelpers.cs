using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using TableFieldApi.Options;

namespace TableFieldApi.Tests.TestSupport;

public static class RepositoryTestHelpers
{
    /// <summary>
    /// An <see cref="IHostEnvironment"/> with an empty ContentRootPath, so the absolute paths
    /// produced by <see cref="TempDataFiles"/> pass through <c>Path.Combine</c> unchanged.
    /// </summary>
    public static IHostEnvironment Environment()
    {
        var mock = new Mock<IHostEnvironment>();
        mock.SetupGet(e => e.ContentRootPath).Returns(string.Empty);
        return mock.Object;
    }

    public static IOptions<DataFileOptions> Options(string tablesPath = "", string fieldsPath = "") =>
        Microsoft.Extensions.Options.Options.Create(new DataFileOptions
        {
            TablesFilePath = tablesPath,
            FieldsFilePath = fieldsPath,
        });
}
