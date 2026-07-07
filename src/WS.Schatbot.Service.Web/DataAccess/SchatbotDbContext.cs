using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.Model.Chat;
using WS.Schatbot.Service.Web.Model.KnowledgeBase;
using WS.Schatbot.Service.Web.Model.Ticket;
using WS.Schatbot.Service.Web.Model.Rag;
using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.DataAccess;

public class SchatbotDbContext : DbContext
{
    public SchatbotDbContext(DbContextOptions<SchatbotDbContext> options) : base(options)
    {
    }

    public DbSet<ChatSession> TChat => Set<ChatSession>();
    public DbSet<ChatMessage> TMessage => Set<ChatMessage>();
    public DbSet<Ticket> TTicket => Set<Ticket>();
    public DbSet<KnowledgeArticle> TKnowledgeArticle => Set<KnowledgeArticle>();
    public DbSet<UserRole> TUserRole => Set<UserRole>();
    public DbSet<SystemPrompt> TSystemPrompt => Set<SystemPrompt>();
    public DbSet<RagDocument> TRagDocument => Set<RagDocument>();
    public DbSet<RagChunk> TRagChunk => Set<RagChunk>();
    public DbSet<User> TUser => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.ToTable("TChat");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(500).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
            entity.HasMany(e => e.Messages)
                  .WithOne(m => m.ChatSession)
                  .HasForeignKey(m => m.FK_ChatSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.ToTable("TMessage");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Role).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("TTicket");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Priority).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(100).IsRequired();
            entity.Property(e => e.AssignedDepartment).HasMaxLength(100);
            entity.Property(e => e.AssignedToEmail).HasMaxLength(200);
            entity.Property(e => e.OcqTicketId).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<KnowledgeArticle>(entity =>
        {
            entity.ToTable("TKnowledgeArticle");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Title).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Tags).HasMaxLength(500);
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("TUserRole");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.UserName).HasMaxLength(200).IsRequired();
            entity.HasIndex(e => e.UserName).IsUnique();
            entity.Property(e => e.Role).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<SystemPrompt>(entity =>
        {
            entity.ToTable("TSystemPrompt");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<RagDocument>(entity =>
        {
            entity.ToTable("TRagDocument");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.FileName).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(50).IsRequired().HasConversion<string>();
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.Property(e => e.StoragePath).HasMaxLength(1000);
            entity.Property(e => e.CreatedBy).HasMaxLength(200).IsRequired();
            entity.HasMany(e => e.Chunks)
                  .WithOne(c => c.RagDocument)
                  .HasForeignKey(c => c.FK_RagDocumentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RagChunk>(entity =>
        {
            entity.ToTable("TRagChunk");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Content).IsRequired();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("TUser");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ObjectId).IsRequired();
            entity.HasIndex(e => e.ObjectId).IsUnique();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200).IsRequired();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Role).HasMaxLength(100);
            entity.Property(e => e.Department).HasMaxLength(100);
            entity.Property(e => e.Bio).HasMaxLength(1000);
            entity.Property(e => e.Language).HasMaxLength(8);
            entity.Property(e => e.EmailVerificationCode).HasMaxLength(10);
            entity.Property(e => e.PasswordResetCode).HasMaxLength(10);
        });
    }
}
