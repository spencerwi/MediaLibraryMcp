module McpToolResults

open System
open System.Collections.Generic
open ModelContextProtocol.Protocol

/// Build a tool result containing a single text block.
let private textResult (text: string) (isError: bool) =
    CallToolResult(
        Content = ResizeArray<ContentBlock>([ TextContentBlock(Text = text) :> ContentBlock ]),
        IsError = Nullable(isError)
    )

let successResult text = textResult text false
let errorResult text = textResult text true
