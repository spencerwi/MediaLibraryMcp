module McpUtils

open System
open System.Collections.Generic
open System.Text.Json
open ModelContextProtocol.Protocol
open ModelContextProtocol.Server

/// Build a tool result containing a single text block.
let internal textResult (text: string) (isError: bool) =
    CallToolResult(
        Content = ResizeArray<ContentBlock>([ TextContentBlock(Text = text) :> ContentBlock ]),
        IsError = Nullable(isError)
    )

let internal successResult text = textResult text false
let internal errorResult text = textResult text true

/// Decode a base64 string, returning None if it is not valid base64.
let internal tryBase64 (value: string) =
    try
        Some(Convert.FromBase64String value)
    with _ ->
        None

/// Build the MRTR request dictionary for a boolean confirmation.
let internal booleanConfirmationRequest (key: string) (message: string) =
    let schema = ElicitRequestParams.RequestSchema() in

    schema.Properties <-
        Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>(
            dict [
                key,
                ElicitRequestParams.BooleanSchema(Type = "boolean", Default = Nullable(false))
                :> ElicitRequestParams.PrimitiveSchemaDefinition
            ]
        )

    schema.Required <- ResizeArray<string>([ key ])

    let elicit =
        ElicitRequestParams(
            Message = message,
            RequestedSchema = schema
        ) in

    Dictionary<string, InputRequest>(
        dict [ key, InputRequest.ForElicitation(elicit) ]
    )

/// Read a boolean confirmation answer from an MRTR retry.
let internal confirmedBoolean (context: RequestContext<CallToolRequestParams>) (key: string) =
    match context.Params.InputResponses with
    | null ->
        false
    | responses ->
        match responses.TryGetValue key with
        | true, response ->
            let result = response.Deserialize(InputResponse.ElicitResultJsonTypeInfo) in
            let mutable confirm = Unchecked.defaultof<JsonElement> in

            result.IsAccepted
            && not (isNull result.Content)
            && result.Content.TryGetValue(key, &confirm)
            && confirm.ValueKind = JsonValueKind.True
        | _ ->
            false
