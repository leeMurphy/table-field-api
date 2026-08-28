using Moq;
using TableFieldApi.Exceptions;
using TableFieldApi.Models;
using TableFieldApi.Repositories;
using TableFieldApi.Services;

namespace TableFieldApi.Tests.Services;

public class TableServiceTests
{
    private readonly Mock<ITableRepository> _tableRepository = new();
    private readonly Mock<IFieldRepository> _fieldRepository = new();
    private readonly TableService _service;

    public TableServiceTests()
    {
        _service = new TableService(_tableRepository.Object, _fieldRepository.Object);
    }

    [Fact]
    public void GetById_ExistingTable_ReturnsIt()
    {
        var table = new Table("1", "Alpha", false);
        _tableRepository.Setup(r => r.GetById("1")).Returns(table);

        Assert.Same(table, _service.GetById("1"));
    }

    [Fact]
    public void GetById_UnknownTable_ThrowsNotFoundException()
    {
        _tableRepository.Setup(r => r.GetById("nope")).Returns((Table?)null);

        Assert.Throws<NotFoundException>(() => _service.GetById("nope"));
    }

    [Fact]
    public void GetWithFields_ExistingTable_ReturnsTableAndItsFields()
    {
        var table = new Table("1", "Alpha", false);
        var fields = new List<Field> { new("f1", "Field One", "1"), new("f2", "Field Two", "1") };
        _tableRepository.Setup(r => r.GetById("1")).Returns(table);
        _fieldRepository.Setup(r => r.GetByTableId("1")).Returns(fields);

        var result = _service.GetWithFields("1");

        Assert.Same(table, result.Table);
        Assert.Same(fields, result.Fields);
    }

    [Fact]
    public void GetWithFields_UnknownTable_ThrowsNotFoundException_AndNeverQueriesFields()
    {
        _tableRepository.Setup(r => r.GetById("nope")).Returns((Table?)null);

        Assert.Throws<NotFoundException>(() => _service.GetWithFields("nope"));

        _fieldRepository.Verify(r => r.GetByTableId(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void Search_DelegatesToRepositoryWithSameQuery()
    {
        var matches = new List<Table> { new("1", "Alpha", false) };
        _tableRepository.Setup(r => r.Search("alp")).Returns(matches);

        Assert.Same(matches, _service.Search("alp"));
    }
}
