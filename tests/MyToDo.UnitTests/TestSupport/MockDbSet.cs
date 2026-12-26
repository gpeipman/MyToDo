using System.Collections;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;

namespace MyToDo.UnitTests.TestSupport;

/// <summary>
/// Wraps an in-memory sequence as a DbSet that supports EF Core's async LINQ operators.
/// Only test infrastructure: production code keeps using the real AppDbContext.
/// </summary>
internal static class MockDbSet
{
    public static DbSet<T> AsMockDbSet<T>(this IEnumerable<T> items) where T : class
    {
        var list = items.ToList();
        var queryable = list.AsQueryable();
        var set = new Mock<DbSet<T>>();
        set.As<IQueryable<T>>().Setup(m => m.Provider).Returns(new TestAsyncQueryProvider<T>(queryable.Provider));
        set.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
        set.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
        set.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());
        set.Setup(m => m.Add(It.IsAny<T>())).Callback<T>(list.Add);
        return set.Object;
    }
}
