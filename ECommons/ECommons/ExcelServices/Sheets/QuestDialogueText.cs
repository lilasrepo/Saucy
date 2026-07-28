using FFXIVClientStructs.FFXIV.Component.Excel;
using Lumina;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ECommons.ExcelServices.Sheets;
//>:(
[Sheet]
public struct QuestDialogueText(ExcelPage page, uint offset, uint row) : IExcelRow<QuestDialogueText>
{
    public ReadOnlySeString Key => page.ReadString(offset, offset);
    public ReadOnlySeString Value => page.ReadString(offset + 4, offset);
    public uint RowId => row;

    // porting-note(api13): official api13 Lumina dropped ExcelPage/RowOffset from IExcelRow<T>
    // (they survive only on RawRow/RawSubrow) -- explicit implementations are CS0539 here.
    // Upstream still declares them against its newer Lumina, so re-drop after every refresh.

    public static QuestDialogueText Create(ExcelPage page, uint offset, uint row)
    {
        return new(page, offset, row);
    }
}
