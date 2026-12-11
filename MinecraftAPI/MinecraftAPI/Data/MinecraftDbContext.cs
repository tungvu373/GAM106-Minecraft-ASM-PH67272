using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using MinecraftAPI.Models;

namespace MinecraftAPI.Data;

public partial class MinecraftDbContext : DbContext
{
    public MinecraftDbContext()
    {
    }

    public MinecraftDbContext(DbContextOptions<MinecraftDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<Craft> Crafts { get; set; }

    public virtual DbSet<DoQuest> DoQuests { get; set; }

    public virtual DbSet<Inventory> Inventories { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<Mode> Modes { get; set; }

    public virtual DbSet<Play> Plays { get; set; }

    public virtual DbSet<PlayResource> PlayResources { get; set; }

    public virtual DbSet<Quest> Quests { get; set; }

    public virtual DbSet<Recipe> Recipes { get; set; }

    public virtual DbSet<RecipeDetail> RecipeDetails { get; set; }

    public virtual DbSet<Resource> Resources { get; set; }

    public virtual DbSet<Transaction> Transactions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Chuỗi kết nối được cấu hình tập trung qua Dependency Injection trong Program.cs (appsettings.json)
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.UId).HasName("PK__Account__DD771E5CC16E2D28");

            entity.ToTable("Account");

            entity.HasIndex(e => e.Email, "UQ__Account__AB6E61641D2FE458").IsUnique();

            entity.HasIndex(e => e.CharName, "UQ__Account__ABC56DFB343B98D9").IsUnique();

            entity.Property(e => e.UId).HasColumnName("uId");
            entity.Property(e => e.CharName)
                .HasMaxLength(50)
                .HasColumnName("charName");
            entity.Property(e => e.Email)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("email");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("password");
        });

        modelBuilder.Entity<Craft>(entity =>
        {
            entity.HasKey(e => e.CId).HasName("PK__Craft__D830D47729B05795");

            entity.ToTable("Craft");

            entity.Property(e => e.CId).HasColumnName("cId");
            entity.Property(e => e.PId).HasColumnName("pID");
            entity.Property(e => e.RcId).HasColumnName("rcID");
            entity.Property(e => e.Time)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("time");

            entity.HasOne(d => d.PIdNavigation).WithMany(p => p.Crafts)
                .HasForeignKey(d => d.PId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Craft_Play");

            entity.HasOne(d => d.Rc).WithMany(p => p.Crafts)
                .HasForeignKey(d => d.RcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Craft_Recipe");
        });

        modelBuilder.Entity<DoQuest>(entity =>
        {
            entity.HasKey(e => e.DqId).HasName("PK__DoQuest__2D1CC058564C27A5");

            entity.ToTable("DoQuest");

            entity.Property(e => e.DqId).HasColumnName("dqId");
            entity.Property(e => e.PId).HasColumnName("pId");
            entity.Property(e => e.QId).HasColumnName("qId");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.Time)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("time");

            entity.HasOne(d => d.PIdNavigation).WithMany(p => p.DoQuests)
                .HasForeignKey(d => d.PId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DoQuest_Play");

            entity.HasOne(d => d.QIdNavigation).WithMany(p => p.DoQuests)
                .HasForeignKey(d => d.QId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DoQuest_Quest");
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(e => e.InId).HasName("PK__Inventor__94BA3A16061341C6");

            entity.ToTable("Inventory");

            entity.HasIndex(e => new { e.PId, e.IId }, "UQ_Inventory").IsUnique();

            entity.Property(e => e.InId).HasColumnName("inId");
            entity.Property(e => e.IId).HasColumnName("iID");
            entity.Property(e => e.PId).HasColumnName("pID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");

            entity.HasOne(d => d.IIdNavigation).WithMany(p => p.Inventories)
                .HasForeignKey(d => d.IId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Inventory_Item");

            entity.HasOne(d => d.PIdNavigation).WithMany(p => p.Inventories)
                .HasForeignKey(d => d.PId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Inventory_Play");
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasKey(e => e.IId).HasName("PK__Item__DC512D922DDAB091");

            entity.ToTable("Item");

            entity.HasIndex(e => e.IName, "UQ__Item__163DA425AABA0747").IsUnique();

            entity.Property(e => e.IId).HasColumnName("iId");
            entity.Property(e => e.IImg)
                .HasMaxLength(255)
                .HasColumnName("iImg");
            entity.Property(e => e.IKind)
                .HasMaxLength(30)
                .HasColumnName("iKind");
            entity.Property(e => e.IName)
                .HasMaxLength(50)
                .HasColumnName("iName");
            entity.Property(e => e.IPrice).HasColumnName("iPrice");
        });

        modelBuilder.Entity<Mode>(entity =>
        {
            entity.HasKey(e => e.MId).HasName("PK__Mode__DF513ED447A4DB65");

            entity.ToTable("Mode");

            entity.HasIndex(e => e.MName, "UQ__Mode__0654D66F4A9FECB0").IsUnique();

            entity.Property(e => e.MId).HasColumnName("mId");
            entity.Property(e => e.MName)
                .HasMaxLength(50)
                .HasColumnName("mName");
        });

        modelBuilder.Entity<Play>(entity =>
        {
            entity.HasKey(e => e.PId).HasName("PK__Play__DD36D562B623529D");

            entity.ToTable("Play");

            entity.Property(e => e.PId).HasColumnName("pId");
            entity.Property(e => e.Exp).HasColumnName("exp");
            entity.Property(e => e.Health)
                .HasDefaultValue(20.0)
                .HasColumnName("health");
            entity.Property(e => e.Hunger)
                .HasDefaultValue(20.0)
                .HasColumnName("hunger");
            entity.Property(e => e.MId).HasColumnName("mID");
            entity.Property(e => e.Time)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("time");
            entity.Property(e => e.UId).HasColumnName("uID");
            entity.Property(e => e.WorldName)
                .HasMaxLength(50)
                .HasColumnName("worldName");

            entity.HasOne(d => d.MIdNavigation).WithMany(p => p.Plays)
                .HasForeignKey(d => d.MId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Play_Mode");

            entity.HasOne(d => d.UIdNavigation).WithMany(p => p.Plays)
                .HasForeignKey(d => d.UId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Play_Account");
        });

        modelBuilder.Entity<PlayResource>(entity =>
        {
            entity.HasKey(e => e.PrId).HasName("PK__PlayReso__466486D58C712483");

            entity.ToTable("PlayResource");

            entity.HasIndex(e => new { e.PId, e.RId }, "UQ_PlayResource").IsUnique();

            entity.Property(e => e.PrId).HasColumnName("prId");
            entity.Property(e => e.PId).HasColumnName("pID");
            entity.Property(e => e.Quantity).HasColumnName("quantity");
            entity.Property(e => e.RId).HasColumnName("rID");

            entity.HasOne(d => d.PIdNavigation).WithMany(p => p.PlayResources)
                .HasForeignKey(d => d.PId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayResource_Play");

            entity.HasOne(d => d.RIdNavigation).WithMany(p => p.PlayResources)
                .HasForeignKey(d => d.RId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlayResource_Resource");
        });

        modelBuilder.Entity<Quest>(entity =>
        {
            entity.HasKey(e => e.QId).HasName("PK__Quest__C276CE09AAB9D1A0");

            entity.ToTable("Quest");

            entity.HasIndex(e => e.QName, "UQ__Quest__05FC09262F69BDBA").IsUnique();

            entity.Property(e => e.QId).HasColumnName("qId");
            entity.Property(e => e.Exp).HasColumnName("exp");
            entity.Property(e => e.IId).HasColumnName("iId");
            entity.Property(e => e.MId).HasColumnName("mId");
            entity.Property(e => e.QName)
                .HasMaxLength(100)
                .HasColumnName("qName");

            entity.HasOne(d => d.IIdNavigation).WithMany(p => p.Quests)
                .HasForeignKey(d => d.IId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Quest_Item");

            entity.HasOne(d => d.MIdNavigation).WithMany(p => p.Quests)
                .HasForeignKey(d => d.MId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Quest_Mode");
        });

        modelBuilder.Entity<Recipe>(entity =>
        {
            entity.HasKey(e => e.RcId).HasName("PK__Recipe__CA284E51706754E1");

            entity.ToTable("Recipe");

            entity.Property(e => e.RcId).HasColumnName("rcId");
            entity.Property(e => e.IId).HasColumnName("iID");
            entity.Property(e => e.RcName)
                .HasMaxLength(100)
                .HasColumnName("rcName");

            entity.HasOne(d => d.IIdNavigation).WithMany(p => p.Recipes)
                .HasForeignKey(d => d.IId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Recipe_Item");
        });

        modelBuilder.Entity<RecipeDetail>(entity =>
        {
            entity.HasKey(e => e.RdId).HasName("PK__RecipeDe__C5665C48E33AD1E8");

            entity.ToTable("RecipeDetail");

            entity.Property(e => e.RdId).HasColumnName("rdId");
            entity.Property(e => e.Quantity)
                .HasDefaultValue(1)
                .HasColumnName("quantity");
            entity.Property(e => e.RId).HasColumnName("rID");
            entity.Property(e => e.RcId).HasColumnName("rcId");

            entity.HasOne(d => d.RIdNavigation).WithMany(p => p.RecipeDetails)
                .HasForeignKey(d => d.RId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RecipeDetail_Resource");

            entity.HasOne(d => d.Rc).WithMany(p => p.RecipeDetails)
                .HasForeignKey(d => d.RcId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RecipeDetail_Recipe");
        });

        modelBuilder.Entity<Resource>(entity =>
        {
            entity.HasKey(e => e.RId).HasName("PK__Resource__C2BEC8F01C7383A9");

            entity.ToTable("Resource");

            entity.HasIndex(e => e.RName, "UQ__Resource__849391F8368DBA66").IsUnique();

            entity.Property(e => e.RId).HasColumnName("rId");
            entity.Property(e => e.RImg)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("rImg");
            entity.Property(e => e.RName)
                .HasMaxLength(50)
                .HasColumnName("rName");
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.TId).HasName("PK__Transact__DC115767B2EBF5ED");

            entity.Property(e => e.TId).HasColumnName("tId");
            entity.Property(e => e.IId).HasColumnName("iId");
            entity.Property(e => e.PId).HasColumnName("pId");
            entity.Property(e => e.Time)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("time");
            entity.Property(e => e.Value).HasColumnName("value");

            entity.HasOne(d => d.IIdNavigation).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.IId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Transactions_Item");

            entity.HasOne(d => d.PIdNavigation).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.PId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Transactions_Play");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
