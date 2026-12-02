module McpConfirmations

open System
open System.Collections.Generic
open System.Text.Json
open ModelContextProtocol.Protocol
open ModelContextProtocol.Server

/// Build the MRTR request dictionary for a boolean confirmation.
let booleanConfirmationRequest (key: string) (message: string) =
    let schema = ElicitRequestParams.RequestSchema()

    schema.Properties <-
        Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>(
            dict
                [
                    key,
                    ElicitRequestParams.BooleanSchema(Type = "boolean", Default = Nullable(false))
                    :> ElicitRequestParams.PrimitiveSchemaDefinition
                ]
        )

    schema.Required <- ResizeArray<string>([ key ])

    let elicit = ElicitRequestParams(Message = message, RequestedSchema = schema)

    Dictionary<string, InputRequest>(dict [ key, InputRequest.ForElicitation(elicit) ])

/// Read a boolean confirmation answer from an MRTR retry.
let confirmedBoolean (context: RequestContext<CallToolRequestParams>) (key: string) =
    match context.Params.InputResponses with
    | null -> false
    | responses ->
        match responses.TryGetValue key with
        | true, response ->
            let result = response.Deserialize(InputResponse.ElicitResultJsonTypeInfo)
            let mutable confirm = Unchecked.defaultof<JsonElement>

            result.IsAccepted
            && not (isNull result.Content)
            && result.Content.TryGetValue(key, &confirm)
            && confirm.ValueKind = JsonValueKind.True
        | _ -> false
