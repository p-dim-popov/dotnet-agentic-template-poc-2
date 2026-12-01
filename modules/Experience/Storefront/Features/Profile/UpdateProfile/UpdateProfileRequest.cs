using System.ComponentModel.DataAnnotations;

namespace Storefront.Features.Profile;

internal sealed record UpdateProfileRequest([property: Required, StringLength(200, MinimumLength = 2)] string DisplayName);
