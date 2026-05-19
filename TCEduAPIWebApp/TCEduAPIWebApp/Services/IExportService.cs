using TCEduAPIWebApp.Models;

namespace TCEduAPIWebApp.Services
{
    public interface IExportService<TEntity>
    where TEntity : Entity
    {
        Task WriteToAsync(Stream stream, IEnumerable<TEntity> entities, CancellationToken cancellationToken);
    }
}
