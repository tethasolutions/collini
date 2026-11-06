export class CreateJobFromActivityAttachmentModel {
    fileName: string;
    displayName: string;
}

export class CreateJobFromActivityModel {
    sourceActivityId: number;
    description: string;
    operatorId: number;
    jobDate: Date;
    expirationDate: Date;
    sourceId: number;
    productTypeId: number;
    attachments: Array<CreateJobFromActivityAttachmentModel> = [];
}
