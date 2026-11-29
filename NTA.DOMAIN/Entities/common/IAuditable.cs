using System;
using System.Collections.Generic;
using System.Text;

namespace NTA.DOMAIN.Common;

public interface IAuditable
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}
