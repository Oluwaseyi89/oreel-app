using Oreel.SharedKernel;
using Oreel.Social.Domain;

namespace Oreel.Social.Application;

/// <summary>Bookmark or un-bookmark a pick. Both are idempotent.</summary>
public sealed class SavePick(IPickRepository picks, ISocialUnitOfWork unitOfWork)
{
    public async Task<Result> SaveAsync(string slug, Guid userId, CancellationToken cancellationToken)
    {
        var pick = await picks.FindBySlugAsync(slug, cancellationToken);
        if (pick is null)
        {
            return SocialErrors.PickNotFound(slug);
        }

        if (await picks.FindSaveAsync(pick.Id, userId, cancellationToken) is null)
        {
            picks.Add(new PickSave(pick.Id, userId));
            pick.RecordSave();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> UnsaveAsync(string slug, Guid userId, CancellationToken cancellationToken)
    {
        var pick = await picks.FindBySlugAsync(slug, cancellationToken);
        if (pick is null)
        {
            return SocialErrors.PickNotFound(slug);
        }

        if (await picks.FindSaveAsync(pick.Id, userId, cancellationToken) is { } save)
        {
            picks.Remove(save);
            pick.RecordUnsave();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
