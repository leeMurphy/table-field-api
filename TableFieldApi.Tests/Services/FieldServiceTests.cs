using Moq;
using TableFieldApi.Exceptions;
using TableFieldApi.Models;
using TableFieldApi.Repositories;
using TableFieldApi.Services;

namespace TableFieldApi.Tests.Services;

public class FieldServiceTests
{
    private readonly Mock<IFieldRepository> _fieldRepository = new();
    private readonly Mock<ITableRepository> _tableRepository = new();
    private readonly FieldService _service;

    public FieldServiceTests()
    {
        _service = new FieldService(_fieldRepository.Object, _tableRepository.Object);
    }

    [Fact]
    public void GetById_ExistingField_ReturnsIt()
    {
        var field = new Field("f1", "Field One", "1");
        _fieldRepository.Setup(r => r.GetById("f1")).Returns(field);

        Assert.Same(field, _service.GetById("f1"));
    }

    [Fact]
    public void GetById_UnknownField_ThrowsNotFoundException()
    {
        _fieldRepository.Setup(r => r.GetById("nope")).Returns((Field?)null);

        Assert.Throws<NotFoundException>(() => _service.GetById("nope"));
    }

    [Fact]
    public void Create_KnownTableId_AddsFieldWithGeneratedIdAndReturnsIt()
    {
        _tableRepository.Setup(r => r.GetById("1")).Returns(new Table("1", "Alpha", false));

        var result = _service.Create("New Field", "1");

        Assert.Equal("New Field", result.Name);
        Assert.Equal("1", result.TableId);
        Assert.True(Guid.TryParse(result.Id, out _));
        _fieldRepository.Verify(r => r.Add(It.Is<Field>(f => f == result)), Times.Once);
    }

    [Fact]
    public void Create_UnknownTableId_ThrowsBadRequestException_AndNeverAddsField()
    {
        _tableRepository.Setup(r => r.GetById("nope")).Returns((Table?)null);

        Assert.Throws<BadRequestException>(() => _service.Create("New Field", "nope"));

        _fieldRepository.Verify(r => r.Add(It.IsAny<Field>()), Times.Never);
    }

    [Fact]
    public void Update_ExistingField_ReturnsFieldWithNewNameSameIdAndTableId()
    {
        _fieldRepository.Setup(r => r.GetById("f1")).Returns(new Field("f1", "Old Name", "1"));
        _fieldRepository.Setup(r => r.Update(It.IsAny<Field>())).Returns(true);

        var result = _service.Update("f1", "New Name");

        Assert.Equal("f1", result.Id);
        Assert.Equal("New Name", result.Name);
        Assert.Equal("1", result.TableId);
    }

    [Fact]
    public void Update_UnknownField_ThrowsNotFoundException_AndNeverCallsRepositoryUpdate()
    {
        _fieldRepository.Setup(r => r.GetById("nope")).Returns((Field?)null);

        Assert.Throws<NotFoundException>(() => _service.Update("nope", "X"));

        _fieldRepository.Verify(r => r.Update(It.IsAny<Field>()), Times.Never);
    }

    [Fact]
    public void Update_FieldDeletedBetweenFetchAndUpdate_ThrowsNotFoundException()
    {
        // Simulates a race: the field existed when read, but another request deleted it before
        // the repository's own atomic Update could apply — Update legitimately returns false here.
        _fieldRepository.Setup(r => r.GetById("f1")).Returns(new Field("f1", "Old Name", "1"));
        _fieldRepository.Setup(r => r.Update(It.IsAny<Field>())).Returns(false);

        Assert.Throws<NotFoundException>(() => _service.Update("f1", "New Name"));
    }

    [Fact]
    public void Delete_ExistingField_DoesNotThrow()
    {
        _fieldRepository.Setup(r => r.Delete("f1")).Returns(true);

        _service.Delete("f1");

        _fieldRepository.Verify(r => r.Delete("f1"), Times.Once);
    }

    [Fact]
    public void Delete_UnknownField_ThrowsNotFoundException()
    {
        _fieldRepository.Setup(r => r.Delete("nope")).Returns(false);

        Assert.Throws<NotFoundException>(() => _service.Delete("nope"));
    }
}
