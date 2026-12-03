using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TradingCompany.BLL.DTOs;
using TradingCompany.BLL.Interfaces;
using TradingCompany.DAL.Data;

namespace TradingCompany.BLL.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly AppDbContext _dbContext;
    private readonly IMapper _mapper;

    public CatalogService(AppDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<ProductLookupDto>> GetActiveProductsAsync(
        CancellationToken cancellationToken = default)
    {
        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Category.IsActive)
            .OrderBy(p => p.Category.Name)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ProductLookupDto>>(products);
    }
}
