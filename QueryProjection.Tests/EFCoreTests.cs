using Microsoft.EntityFrameworkCore;

namespace QueryProjection.Tests;

[TestClass]
public sealed class EFCoreTests : IDisposable
{
    private readonly AppContext _context;

    private const string FirstName = "John";
    private const string LastName = "Doe";
    private const int Age = 21;
    private const string FavouriteSnack = "Cookies";
    private const string FavouriteAnimal = "Lion";

    public EFCoreTests()
    {
        _context = new AppContext();
        _context.Database.EnsureDeleted();
        _context.Database.EnsureCreated();

        var idCard = new IdCard()
        {
            FirstName = FirstName,
            LastName = LastName,
            Age = Age
        };
        _context.People.Add(new Person()
        {
            FavouriteSnack = FavouriteSnack,
            FavouriteAnimal = FavouriteAnimal,
            IdCard = idCard
        });
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [TestMethod]
    public void CanProject_OneLayer_Successfully()
    {
        var fromToMapping = new List<IMapping<Person>>()
        {
            new FromToMapping<Person>(to: "FavSnack", from: "FavouriteSnack"),
            new CustomMapping<Person, bool>(to: "HasLionAsAnimal", from: x => x.FavouriteAnimal.Contains(FavouriteAnimal))
        };

        var query = _context.People.Project(fromToMapping);
        var queryString = query.ToQueryString();
        queryString.ShouldNotContain(nameof(Person.IdCard));
        queryString.ShouldContain(nameof(Person.FavouriteSnack));
        queryString.ShouldContain(nameof(Person.FavouriteAnimal));

        var result = query.First();
        var fields = result.GetType().GetFields();
        fields.Length.ShouldBe(2);

        var field = fields.FirstOrDefault(x => x.Name == "FavSnack").ShouldNotBeNull();
        field.GetValue(result).ShouldBe(FavouriteSnack);

        field = fields.FirstOrDefault(x => x.Name == "HasLionAsAnimal").ShouldNotBeNull();
        field.GetValue(result).ShouldBe(true);
    }

    [TestMethod]
    public void CanProject_TwoLayers_Successfully()
    {
        var fromToMapping = new List<IMapping<Person>>()
        {
            new FromToMapping<Person>(to: "FirstName" , from: "IdCard.FirstName"),
            new CustomMapping<Person, bool>(to: "HasJohnOnIdCard", from: x => x.IdCard.FirstName.Contains(FirstName))
        };

        var query = _context.People.Project(fromToMapping);
        var queryString = query.ToQueryString();
        queryString.ShouldContain(nameof(Person.IdCard));
        queryString.ShouldNotContain(nameof(Person.FavouriteAnimal));
        queryString.ShouldNotContain(nameof(Person.FavouriteSnack));

        var result = query.First();
        var fields = result.GetType().GetFields();
        fields.Length.ShouldBe(2);

        var field = fields.FirstOrDefault(x => x.Name == "FirstName").ShouldNotBeNull();
        field.GetValue(result).ShouldBe(FirstName);

        field = fields.FirstOrDefault(x => x.Name == "HasJohnOnIdCard").ShouldNotBeNull();
        field.GetValue(result).ShouldBe(true);
    }
}

public class AppContext : DbContext
{
    public DbSet<Person> People { get; set; }
    public DbSet<IdCard> IdCards { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source=QueryProjection.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>()
            .HasOne(x => x.IdCard)
            .WithOne(x => x.Person)
            .HasForeignKey<Person>(x => x.IdCardId);
    }
}

public class Person
{
    public int Id { get; set; }
    public string FavouriteSnack { get; set; } = null!;
    public string FavouriteAnimal { get; set; } = null!;
    public IdCard IdCard { get; set; } = null!;
    public int IdCardId { get; set; }
}

public class IdCard
{
    public int Id { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public int Age { get; set; }
    public Person Person { get; set; } = null!;
    public int PersonId { get; set; }
}