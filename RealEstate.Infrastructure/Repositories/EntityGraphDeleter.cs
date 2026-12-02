using Microsoft.EntityFrameworkCore;

namespace RealEstate.Infrastructure.Repositories
{
    /// <summary>
    /// The database foreign keys are created with NO ACTION (see RealEstateNewDBQueries.sql),
    /// so deleting a parent row directly fails with a FK violation. These helpers remove /
    /// detach the dependent rows explicitly, inside a transaction, before deleting the parent.
    /// </summary>
    internal static class EntityGraphDeleter
    {
        public static async Task<bool> DeletePropertyAsync(RealEstateDbContext context, int propertyId)
        {
            var exists = await context.Properties.AnyAsync(p => p.PropertyID == propertyId);
            if (!exists) return false;

            await using var tx = await context.Database.BeginTransactionAsync();

            await DeletePropertyChildrenAsync(context, context.Properties.Where(p => p.PropertyID == propertyId).Select(p => p.PropertyID));
            await context.Properties.Where(p => p.PropertyID == propertyId).ExecuteDeleteAsync();

            await tx.CommitAsync();
            return true;
        }

        public static async Task<bool> DeleteUserAsync(RealEstateDbContext context, int userId)
        {
            var exists = await context.Users.AnyAsync(u => u.UserID == userId);
            if (!exists) return false;

            await using var tx = await context.Database.BeginTransactionAsync();

            // Reviews this user wrote about others: keep the review, drop the link (history by design)
            await context.AgentReviews.Where(r => r.ReviewerID == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReviewerID, (int?)null));
            await context.BuilderReviews.Where(r => r.ReviewerID == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReviewerID, (int?)null));

            // ---- Agent profile ----
            var agentIds = context.Agents.Where(a => a.UserID == userId).Select(a => a.AgentID);
            await context.AgentExpertise.Where(e => agentIds.Contains(e.AgentID)).ExecuteDeleteAsync();
            await context.AgentStats.Where(s => agentIds.Contains(s.AgentID)).ExecuteDeleteAsync();
            await context.AgentReviews.Where(r => agentIds.Contains(r.AgentID)).ExecuteDeleteAsync();
            // Listings stay in the DB for history but are unlinked and taken offline
            var now = DateTime.UtcNow;
            await context.Properties.Where(p => p.AgentID != null && agentIds.Contains(p.AgentID.Value))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.IsActive, false)
                    .SetProperty(p => p.ExpiredAt, (DateTime?)now)
                    .SetProperty(p => p.AgentPackageID, (int?)null)
                    .SetProperty(p => p.AgentID, (int?)null));
            // Purchased plan periods (they reference Agents and Payments)
            await context.AgentPackages.Where(ap => agentIds.Contains(ap.AgentID)).ExecuteDeleteAsync();
            await context.Agents.Where(a => a.UserID == userId).ExecuteDeleteAsync();

            // ---- Builder profile ----
            var builderIds = context.Builders.Where(b => b.UserID == userId).Select(b => b.BuilderID);
            var projectIds = context.BuilderProjects.Where(p => builderIds.Contains(p.BuilderID)).Select(p => p.ProjectID);
            await context.ProjectMedia.Where(m => projectIds.Contains(m.ProjectID)).ExecuteDeleteAsync();
            await context.BuilderProjects.Where(p => builderIds.Contains(p.BuilderID)).ExecuteDeleteAsync();
            await context.BuilderSpecialties.Where(s => builderIds.Contains(s.BuilderID)).ExecuteDeleteAsync();
            await context.BuilderAwards.Where(a => builderIds.Contains(a.BuilderID)).ExecuteDeleteAsync();
            await context.BuilderContactInquiries.Where(i => builderIds.Contains(i.BuilderID)).ExecuteDeleteAsync();
            await context.BuilderReviews.Where(r => builderIds.Contains(r.BuilderID)).ExecuteDeleteAsync();
            await context.BuilderStats.Where(s => builderIds.Contains(s.BuilderID)).ExecuteDeleteAsync();
            // Verification requests reference Builders and Payments
            await context.BuilderVerificationRequests.Where(r => builderIds.Contains(r.BuilderID)).ExecuteDeleteAsync();
            await context.Builders.Where(b => b.UserID == userId).ExecuteDeleteAsync();

            // ---- User-owned rows ----
            await context.UserCertifications.Where(c => c.UserID == userId).ExecuteDeleteAsync();
            await context.Payments.Where(p => p.UserID == userId).ExecuteDeleteAsync();
            await context.Users.Where(u => u.UserID == userId).ExecuteDeleteAsync();

            await tx.CommitAsync();
            return true;
        }

        private static async Task DeletePropertyChildrenAsync(RealEstateDbContext context, IQueryable<int> propertyIds)
        {
            await context.PropertyMedia.Where(m => propertyIds.Contains(m.PropertyID)).ExecuteDeleteAsync();
            await context.PropertyFeatures.Where(f => propertyIds.Contains(f.PropertyID)).ExecuteDeleteAsync();
            await context.PropertyAmenities.Where(a => propertyIds.Contains(a.PropertyID)).ExecuteDeleteAsync();
            await context.PropertyNearby.Where(n => propertyIds.Contains(n.PropertyID)).ExecuteDeleteAsync();
            await context.PropertyInquiries.Where(i => propertyIds.Contains(i.PropertyID)).ExecuteDeleteAsync();
            await context.Payments.Where(p => p.PropertyID != null && propertyIds.Contains(p.PropertyID.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.PropertyID, (int?)null));
        }
    }
}
