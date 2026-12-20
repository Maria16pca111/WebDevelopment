using System.Text.RegularExpressions;
using API.Entities;
using datingapp.API.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Group = API.Entities.Group;

namespace datingapp.API.Data
{
    public class AppDbContext(DbContextOptions options) : IdentityDbContext<AppUser> (options)
    {
        //public DbSet<AppUser> Users { get; set; } // Users table
        public DbSet<Member> Members { get; set; }
        public DbSet<Photo> Photos { get; set; }

        public DbSet<MemberLike> Likes {get; set; }

        public DbSet<Message> Messages { get; set; }

        public DbSet<Group> Groups {get; set;}

        public DbSet<Connection> Connections {get; set;}

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<IdentityRole>()
            .HasData(
                new IdentityRole { Id = "member-id", Name="Member", NormalizedName ="MEMBER", ConcurrencyStamp = "b281550f-3f29-455b-b49c-8efecd06afc7"},
                new IdentityRole { Id = "moderator-id", Name="Moderator", NormalizedName ="MODERATOR", ConcurrencyStamp = "9ca17b99-80be-4818-bb7c-5076e3359f8c"},
                new IdentityRole { Id = "admin-id", Name="Admin", NormalizedName ="ADMIN", ConcurrencyStamp = "4ab9e877-6a67-4577-b41f-fe4ba3787f04"}
            );

            modelBuilder.Entity<Message>()
            .HasOne(x=> x.Recipient)
            .WithMany(m=> m.MessagesReceived)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Message>()
            .HasOne(x=>x.Sender)
            .WithMany(m=> m.MessagesSent)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MemberLike>()
            .HasKey(x=> new {x.SourceMemberId, x.TargetMemberId});

            modelBuilder.Entity<MemberLike>()
            .HasOne(s=>s.SourceMember)
            .WithMany(t=> t.LikedMembers)
            .HasForeignKey(s => s.SourceMemberId)
            .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MemberLike>()
            .HasOne(s=> s. TargetMember)
            .WithMany (t=> t.LikedByMembers)
            .HasForeignKey(s => s.TargetMemberId)
            .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.HasKey(u => u.Id);
                entity.HasOne(u => u.Member)
                      .WithOne(m => m.User)
                      .HasForeignKey<Member>(m => m.Id)
                      .IsRequired();
            });

            modelBuilder.Entity<Member>(entity =>
            {
                entity.HasKey(m => m.Id);
                entity.Property(m => m.Id).ValueGeneratedNever();
            });

            var dateTimeConverter = new ValueConverter<DateTime, DateTime>(
                v => v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
            );

            var nullableDateTimeConverter = new ValueConverter<DateTime?, DateTime?>(
                v => v.HasValue ? v.Value.ToUniversalTime() : null,
                v =>  v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null
            );


            foreach(var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach(var property in entityType.GetProperties())
                {
                    if(property.ClrType == typeof(DateTime))
                    {
                        property.SetValueConverter(dateTimeConverter);
                    }

                    else if (property.ClrType == typeof(DateTime?))
                    {
                        property.SetValueConverter(nullableDateTimeConverter);
                    }
                }
            }
        }
    }
}