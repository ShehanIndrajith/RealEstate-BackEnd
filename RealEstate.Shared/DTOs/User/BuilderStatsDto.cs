using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RealEstate.Shared.DTOs.User
{
    public class BuilderStatsDto
    {
        public int TotalProjects { get; set; }
        public int Completed { get; set; }
        public int Ongoing { get; set; }
        public decimal? AvgRating { get; set; }
        public int TotalSales { get; set; }
    }
}
