using ConfluenceRetrievalApi.Models.Storage;
using Microsoft.EntityFrameworkCore;

namespace ConfluenceRetrievalApi.Data;

public sealed class AppDbContext : DbContext
{
    public DbSet<PageEntity> Pages => Set<PageEntity>();
    public DbSet<ChunkEntity> Chunks => Set<ChunkEntity>();
    public DbSet<ChunkEmbeddingEntity> ChunkEmbeddings => Set<ChunkEmbeddingEntity>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PageEntity>(entity =>
        {
            entity.ToTable("Pages");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Title).IsRequired();
            entity.Property(e => e.SpaceKey).IsRequired();
            entity.Property(e => e.AncestorsPath);
            entity.Property(e => e.Url);
            entity.Property(e => e.VersionNumber);
            entity.Property(e => e.LastModified);
        });

        modelBuilder.Entity<ChunkEntity>(entity =>
        {
            entity.ToTable("Chunks");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.ContextPrefix);
            entity.Property(e => e.ChunkIndex);

            entity.HasOne(e => e.Page)
                .WithMany(p => p.Chunks)
                .HasForeignKey(e => e.PageId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.PageId);
        });

        modelBuilder.Entity<ChunkEmbeddingEntity>(entity =>
        {
            entity.ToTable("ChunkEmbeddings");
            entity.HasKey(e => e.ChunkId);
            entity.Property(e => e.ChunkId).ValueGeneratedNever();
            entity.Property(e => e.Model).IsRequired();
            entity.Property(e => e.Dimensions);
            entity.Property(e => e.VectorBlob).IsRequired();
            entity.Property(e => e.CreatedUtc).IsRequired();

            entity.HasOne<ChunkEntity>()
                .WithOne()
                .HasForeignKey<ChunkEmbeddingEntity>(e => e.ChunkId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.Model);
        });
    }
}
