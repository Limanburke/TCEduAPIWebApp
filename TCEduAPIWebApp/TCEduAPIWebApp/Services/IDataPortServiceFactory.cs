using TCEduAPIWebApp.Models;

namespace TCEduAPIWebApp.Services
{
    public interface IDataPortServiceFactory<TEntity> where TEntity : Entity
    {
        IExportService<TEntity> GetExportService(string contentType);
    }
}