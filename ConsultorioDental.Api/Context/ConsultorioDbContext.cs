using ConsultorioDental.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultorioDental.Api.Context;

public class ConsultorioDbContext : DbContext
{
    public ConsultorioDbContext(DbContextOptions<ConsultorioDbContext> options) : base(options) { }

    public DbSet<Dentista> Dentistas => Set<Dentista>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Tratamiento> Tratamientos => Set<Tratamiento>();
    public DbSet<Cita> Citas => Set<Cita>();

    public DbSet<Cita> Cita => Set<Cita>();

    public DbSet<CitaTratamiento> CitaTratamientos => Set<CitaTratamiento>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Bitacora> Bitacora => Set<Bitacora>();
    public DbSet<Odontograma> Odontograma => Set<Odontograma>();
    public DbSet<OdontogramaCara> OdontogramaCaras => Set<OdontogramaCara>();
    public DbSet<CitaDiente> CitaDientes => Set<CitaDiente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Bitácora: cada registro apunta a su usuario. Restrict:
        // un usuario con registros en bitácora no se puede borrar
        // (además, los usuarios nunca se borran, solo se desactivan).
        modelBuilder.Entity<Bitacora>()
            .HasOne(b => b.Usuario)
            .WithMany()
            .HasForeignKey(b => b.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // NombreUsuario único: no puede haber dos usuarios "admin".
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.NombreUsuario)
            .IsUnique();

        // 2026-12-03 (dentista): el usuario Dentista va ligado a un
        // dentista. Restrict: no se puede borrar un dentista que
        // tenga un usuario ligado (además, los dentistas solo se
        // desactivan, no se borran).
        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.Dentista)
            .WithMany()
            .HasForeignKey(u => u.DentistaId)
            .OnDelete(DeleteBehavior.Restrict);

        // 2026-12-03 (odontograma): un paciente tiene a lo más un
        // registro por diente; el estado solo admite los 8 valores.
        modelBuilder.Entity<Odontograma>()
            .HasOne(o => o.Paciente)
            .WithMany()
            .HasForeignKey(o => o.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Odontograma>()
            .HasIndex(o => new { o.PacienteId, o.NumeroDiente })
            .IsUnique();

        // 2026-12-03 (caras del diente): clave compuesta
        // (OdontogramaId, Cara): una cara no se repite en el
        // mismo diente.
        modelBuilder.Entity<OdontogramaCara>()
            .HasKey(oc => new { oc.OdontogramaId, oc.Cara });
        modelBuilder.Entity<OdontogramaCara>()
            .HasOne(oc => oc.Odontograma)
            .WithMany(o => o.Caras)
            .HasForeignKey(oc => oc.OdontogramaId);
        modelBuilder.Entity<Odontograma>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Odontograma_Estado",
                "Estado IN ('Sano','Caries','Obturado','Corona','Endodoncia','Ausente','Implante','Fracturado')"));

        modelBuilder.Entity<Cita>()
            .HasOne(c => c.Paciente)
            .WithMany(p => p.Citas)
            .HasForeignKey(c => c.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Cita>()
            .HasOne(c => c.Dentista)
            .WithMany(d => d.Citas)
            .HasForeignKey(c => c.DentistaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Cita>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Citas_Estado",
                "Estado IN ('Programada','Confirmada','Completada','Cancelada','NoAsistio')"));

        modelBuilder.Entity<CitaTratamiento>()
            .HasOne(ct => ct.Cita)
            .WithMany(c => c.CitaTratamientos)
            .HasForeignKey(ct => ct.CitaId);

        // 2026-12-03 (dientes de la cita): clave compuesta
        // (CitaId, NumeroDiente): un diente no se repite en la
        // misma cita.
        modelBuilder.Entity<CitaDiente>()
            .HasKey(cd => new { cd.CitaId, cd.NumeroDiente });
        modelBuilder.Entity<CitaDiente>()
            .HasOne(cd => cd.Cita)
            .WithMany(c => c.CitaDientes)
            .HasForeignKey(cd => cd.CitaId);

        modelBuilder.Entity<CitaTratamiento>()
            .HasOne(ct => ct.Tratamiento)
            .WithMany(t => t.CitaTratamientos)
            .HasForeignKey(ct => ct.TratamientoId);

        modelBuilder.Entity<CitaTratamiento>()
            .HasIndex(ct => new { ct.CitaId, ct.TratamientoId })
            .IsUnique();

        modelBuilder.Entity<Pago>()
            .HasOne(p => p.Cita)
            .WithMany(c => c.Pagos)
            .HasForeignKey(p => p.CitaId);

        modelBuilder.Entity<Pago>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Pagos_MetodoPago",
                "MetodoPago IN ('Efectivo','Tarjeta','Transferencia','Otro')"));
    }
}
