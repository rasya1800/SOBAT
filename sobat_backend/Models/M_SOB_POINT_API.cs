using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("M_SOB_POINT_API")]
public class M_SOB_POINT_API
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ID_ { get; set; }

    [Required]
    [MaxLength(200)]
    public string NAME { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? DESCRIPTION { get; set; }

    [Required]
    [MaxLength(50)]
    public string CODE { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? LOGO { get; set; }

    public decimal AMOUNT { get; set; }

    public string? ADMINFEE { get; set; }

    [MaxLength(100)]
    public string? BILLER { get; set; }

    [MaxLength(100)]
    public string? CATEGORY { get; set; }

    public bool ACTIVE { get; set; }

    [Column("TYPE_")]
    [MaxLength(50)]
    public string? TYPE_ { get; set; }

    [MaxLength(50)]
    public int? USERUPDATE { get; set; }

    public DateTime LASTUPDATE { get; set; }
}
