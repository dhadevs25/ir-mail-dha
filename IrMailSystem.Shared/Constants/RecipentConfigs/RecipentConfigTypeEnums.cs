using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IrMailSystem.Shared.Constants.RecipentConfigs
{
    public enum RecipentConfigTypeEnums
    {
        /// <summary>
        /// nhóm cấu hình người nhận
        /// </summary>
        TO = 1,

        /// <summary>
        /// Nhóm cấu hình người nhận CC
        /// </summary>
        CC = 2,

        /// <summary>
        /// Nhóm cấu hình người nhận BCC
        /// </summary>
        BCC = 3
    }
}
