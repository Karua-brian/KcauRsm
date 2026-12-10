# KCAU-RSMS Business Rules

## Request ownership
- Every request belongs to the student who submitted it.
- Students may view only their own requests.
- Staff access is restricted to their authorized service areas.
- Authorization must be enforced on the server.

## Request creation
- Every request has a unique internal identifier.
- Every request has a unique public reference.
- Every request belongs to a valid service category.
- Every request has a non-empty description.
- New requests start in the Submitted state.
- The system records when the request was created.

## Request assignment
- Only authorized staff may assign requests.
- An assigned staff member must be authorized for the request's service area.
- Assignment changes must be recorded.

## Request lifecycle
- Supported states are Submitted, Assigned, InProgress,
  AwaitingInformation, Resolved and Closed.
- Status changes must follow defined transitions.
- A request cannot be resolved without resolution details.
- A closed request cannot be modified through ordinary workflow actions.
- Every status change records the actor, time and relevant details.

## Security and accountability
- Users must authenticate before accessing protected functions.
- Students cannot select another student's identity when submitting.
- Staff cannot access requests outside their authorized scope.
- Important changes must be auditable.
- Development and testing must use fictional student records.
