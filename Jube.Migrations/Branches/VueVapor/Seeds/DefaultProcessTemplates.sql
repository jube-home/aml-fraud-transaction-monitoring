INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('f9b34e59-beaf-f11a-92b9-4cdf329df3c2', 'decision-review', 1, 1, 'Review and decide',
        'One person other than the requester reviews a decision request and approves or rejects it. Seven days without a review expires it. Works for every kind of decision.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="decision-review-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="decision-review" name="Review and decide" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: One person other than the requester reviews a decision request and approves or rejects it.
Starts when: A decision request is made on a case and a binding starts this process for it.
Produces: The request is applied, rejected, expired after seven days without a review, or marked as could not settle.
        Owner : People holding the Administrator or Process Reviewer role review it.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Requested"><bpmn : documentation>A decision request is made on a case
        and a binding starts this process for it.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "review" name = "Review the request" camunda : candidateGroups=
        "Administrator,Process Reviewer"><bpmn : documentation>Read the request and its reason.Approve it if the action
        should go ahead, or reject it and say why.</ bpmn : documentation><bpmn : extensionElements><camunda :
        properties><camunda : property name = "jube.differentPerson" value = "true" /><camunda : property name =
        "jube.due" value = "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "timeout" name = "P7D" attachedToRef= "review"><bpmn : documentation>Waits seven
        days for the review.If nobody has reviewed the request by then it expires.</ bpmn : documentation><bpmn :
        timerEventDefinition><bpmn : timeDuration>P7D</ bpmn : timeDuration></ bpmn : timerEventDefinition></ bpmn :
        boundaryEvent>
           <bpmn : exclusiveGateway id= "route" name = "Rejected?" default = "toApply"><bpmn : documentation>Decides
        whether the reviewer rejected the request.A rejection goes to Reject, anything else is applied.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="apply" name="Apply" camunda:type="external" camunda:topic="jube.decision.apply"><bpmn:documentation>Applies the requested decision to the case,
        once enough people other than the requester have approved it.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="applyFailed" attachedToRef="apply"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="reject" name="Reject" camunda:type="external" camunda:topic="jube.decision.reject"><bpmn:documentation>Rejects the request and tells the person who made it.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="rejectFailed" attachedToRef="reject"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="expire" name="Expire" camunda:type="external" camunda:topic="jube.decision.expire"><bpmn:documentation>Expires the request because nobody reviewed it in time.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="expireFailed" attachedToRef="expire"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneApplied" name="Applied"><bpmn:documentation>The request was approved and applied to the case.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Rejected"><bpmn:documentation>The request was rejected and the person who made it was told.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneExpired" name="Expired"><bpmn:documentation>Nobody reviewed the request in seven days, so it expired.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Could not settle"><bpmn:documentation>The request could not be settled, so the process stops here and an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toReview" sourceRef="start" targetRef="review"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="review" targetRef="route"/>
<bpmn:sequenceFlow id="toReject" sourceRef="route" targetRef="reject" name="Rejected"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApply" sourceRef="route" targetRef="apply" name="Approved"/>
<bpmn:sequenceFlow id="appliedEnd" sourceRef="apply" targetRef="doneApplied"/>
<bpmn:sequenceFlow id="rejectedEnd" sourceRef="reject" targetRef="doneRejected"/>
<bpmn:sequenceFlow id="toExpire" sourceRef="timeout" targetRef="expire"/>
<bpmn:sequenceFlow id="expiredEnd" sourceRef="expire" targetRef="doneExpired"/>
<bpmn:sequenceFlow id="applyToReject" sourceRef="applyFailed" targetRef="reject"/>
<bpmn:sequenceFlow id="rejectToFailed" sourceRef="rejectFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="expireToFailed" sourceRef="expireFailed" targetRef="doneFailed"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="decision-review-diagram"><bpmndi:BPMNPlane id="decision-review-plane" bpmnElement="decision-review">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="timeout-shape" bpmnElement="timeout"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="450" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="apply-shape" bpmnElement="apply"><dc:Bounds x="595" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="applyFailed-shape" bpmnElement="applyFailed"><dc:Bounds x="613" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reject-shape" bpmnElement="reject"><dc:Bounds x="595" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rejectFailed-shape" bpmnElement="rejectFailed"><dc:Bounds x="613" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expire-shape" bpmnElement="expire"><dc:Bounds x="255" y="430" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expireFailed-shape" bpmnElement="expireFailed"><dc:Bounds x="273" y="492" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApplied-shape" bpmnElement="doneApplied"><dc:Bounds x="797" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneExpired-shape" bpmnElement="doneExpired"><dc:Bounds x="457" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="797" y="572" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="355" y="230"/><di:waypoint x="450" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReject-edge" bpmnElement="toReject"><di:waypoint x="500" y="230"/><di:waypoint x="547" y="230"/><di:waypoint x="547" y="350"/><di:waypoint x="595" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApply-edge" bpmnElement="toApply"><di:waypoint x="500" y="230"/><di:waypoint x="547" y="230"/><di:waypoint x="547" y="110"/><di:waypoint x="595" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="appliedEnd-edge" bpmnElement="appliedEnd"><di:waypoint x="695" y="110"/><di:waypoint x="797" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectedEnd-edge" bpmnElement="rejectedEnd"><di:waypoint x="695" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toExpire-edge" bpmnElement="toExpire"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="470"/><di:waypoint x="255" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expiredEnd-edge" bpmnElement="expiredEnd"><di:waypoint x="355" y="470"/><di:waypoint x="457" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="applyToReject-edge" bpmnElement="applyToReject"><di:waypoint x="631" y="168"/><di:waypoint x="631" y="350"/><di:waypoint x="595" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectToFailed-edge" bpmnElement="rejectToFailed"><di:waypoint x="631" y="408"/><di:waypoint x="631" y="590"/><di:waypoint x="797" y="590"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expireToFailed-edge" bpmnElement="expireToFailed"><di:waypoint x="291" y="528"/><di:waypoint x="291" y="590"/><di:waypoint x="797" y="590"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '29639490cd4f6af8384bc8e7a3a6fe67de6ed52251a042d62e9f32cdf5860bd1', 4, 90,
        '["jube.decision.apply","jube.decision.expire","jube.decision.reject"]', '[]', '[]', NULL, 1,
        now() at time zone 'utc', 'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('7fa1556f-099f-55a0-825c-9da5fc2de067', 'decision-two-reviews', 1, 1, 'Two reviews then decide',
        'Two different people other than the requester review a decision request one after the other; either can reject it, and both must approve before it is applied. Bind it with two required approvers for the strongest check. Seven days without a review at either step expires it.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="decision-two-reviews-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="decision-two-reviews" name="Two reviews then decide" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Two different people other than the requester review a decision request one after the other, and
        both must approve it.
        Starts when : A decision request is made on a case and a binding that asks for two approvers starts this process
        for it.
        Produces : The request is applied, rejected by either reviewer, expired after seven days without a review, or
        marked as could not settle.
        Owner : People holding the Administrator or Process Reviewer role review it.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Requested"><bpmn : documentation>A decision request is made on a case
        and a binding that asks for two approvers starts this process for it.</ bpmn : documentation></ bpmn :
        startEvent>
           <bpmn : userTask id= "first" name = "First review" camunda : candidateGroups=
        "Administrator,Process Reviewer"><bpmn : documentation>Read the request and its reason.Approve it if the action
        should go ahead, or reject it and say why.A second person reviews it after you.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.differentPerson" value = "true" /><
        camunda : property name = "jube.due" value = "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn
        : userTask>
           <bpmn : boundaryEvent id= "firstTimeout" name = "P7D" attachedToRef= "first"><bpmn : documentation>Waits
        seven days for the first review.If nobody has reviewed the request by then it expires.</ bpmn : documentation><
        bpmn : timerEventDefinition><bpmn : timeDuration>P7D</ bpmn : timeDuration></ bpmn : timerEventDefinition></
        bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "firstRoute" name = "Rejected?" default = "toSecond"><bpmn : documentation>
        Decides whether the first reviewer rejected the request.A rejection goes to Reject, anything else goes to the second review.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="second" name="Second review" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>Read the request and its reason. The first reviewer approved it. Approve it if the action should go ahead, or
        reject it and say why.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda :
        property name = "jube.differentPerson" value = "true" /><camunda : property name = "jube.due" value = "P2D" /></
        camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "secondTimeout" name = "P7D" attachedToRef= "second"><bpmn : documentation>Waits
        seven days for the second review.If nobody has reviewed the request by then it expires.</ bpmn : documentation><
        bpmn : timerEventDefinition><bpmn : timeDuration>P7D</ bpmn : timeDuration></ bpmn : timerEventDefinition></
        bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "secondRoute" name = "Rejected?" default = "toApply"><bpmn : documentation>
        Decides whether the second reviewer rejected the request.A rejection goes to Reject, anything else is applied.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="apply" name="Apply" camunda:type="external" camunda:topic="jube.decision.apply"><bpmn:documentation>Applies the requested decision to the case,
        once both reviewers have approved it.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="applyFailed" attachedToRef="apply"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="reject" name="Reject" camunda:type="external" camunda:topic="jube.decision.reject"><bpmn:documentation>Rejects the request and tells the person who made it.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="rejectFailed" attachedToRef="reject"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="expire" name="Expire" camunda:type="external" camunda:topic="jube.decision.expire"><bpmn:documentation>Expires the request because nobody reviewed it in time.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="expireFailed" attachedToRef="expire"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneApplied" name="Applied"><bpmn:documentation>Both reviewers approved and the request was applied to the case.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Rejected"><bpmn:documentation>A reviewer rejected the request and the person who made it was told.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneExpired" name="Expired"><bpmn:documentation>Nobody reviewed the request in time, so it expired.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Could not settle"><bpmn:documentation>The request could not be settled, so the process stops here and an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toFirst" sourceRef="start" targetRef="first"/>
<bpmn:sequenceFlow id="toFirstRoute" sourceRef="first" targetRef="firstRoute"/>
<bpmn:sequenceFlow id="firstToReject" sourceRef="firstRoute" targetRef="reject" name="Rejected by the first reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty first_outcome and first_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toSecond" sourceRef="firstRoute" targetRef="second" name="Approved by the first reviewer"/>
<bpmn:sequenceFlow id="toSecondRoute" sourceRef="second" targetRef="secondRoute"/>
<bpmn:sequenceFlow id="secondToReject" sourceRef="secondRoute" targetRef="reject" name="Rejected by the second reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty second_outcome and second_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApply" sourceRef="secondRoute" targetRef="apply" name="Approved by both reviewers"/>
<bpmn:sequenceFlow id="appliedEnd" sourceRef="apply" targetRef="doneApplied"/>
<bpmn:sequenceFlow id="rejectedEnd" sourceRef="reject" targetRef="doneRejected"/>
<bpmn:sequenceFlow id="firstExpires" sourceRef="firstTimeout" targetRef="expire"/>
<bpmn:sequenceFlow id="secondExpires" sourceRef="secondTimeout" targetRef="expire"/>
<bpmn:sequenceFlow id="expiredEnd" sourceRef="expire" targetRef="doneExpired"/>
<bpmn:sequenceFlow id="applyToReject" sourceRef="applyFailed" targetRef="reject"/>
<bpmn:sequenceFlow id="rejectToFailed" sourceRef="rejectFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="expireToFailed" sourceRef="expireFailed" targetRef="doneFailed"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="decision-two-reviews-diagram"><bpmndi:BPMNPlane id="decision-two-reviews-plane" bpmnElement="decision-two-reviews">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="first-shape" bpmnElement="first"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="firstTimeout-shape" bpmnElement="firstTimeout"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="firstRoute-shape" bpmnElement="firstRoute" isMarkerVisible="true"><dc:Bounds x="450" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="second-shape" bpmnElement="second"><dc:Bounds x="595" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="secondTimeout-shape" bpmnElement="secondTimeout"><dc:Bounds x="613" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="secondRoute-shape" bpmnElement="secondRoute" isMarkerVisible="true"><dc:Bounds x="790" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="apply-shape" bpmnElement="apply"><dc:Bounds x="935" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="applyFailed-shape" bpmnElement="applyFailed"><dc:Bounds x="953" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reject-shape" bpmnElement="reject"><dc:Bounds x="935" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rejectFailed-shape" bpmnElement="rejectFailed"><dc:Bounds x="953" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expire-shape" bpmnElement="expire"><dc:Bounds x="425" y="430" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expireFailed-shape" bpmnElement="expireFailed"><dc:Bounds x="443" y="492" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApplied-shape" bpmnElement="doneApplied"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="1137" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneExpired-shape" bpmnElement="doneExpired"><dc:Bounds x="627" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="1137" y="572" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toFirst-edge" bpmnElement="toFirst"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFirstRoute-edge" bpmnElement="toFirstRoute"><di:waypoint x="355" y="230"/><di:waypoint x="450" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="firstToReject-edge" bpmnElement="firstToReject"><di:waypoint x="500" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSecond-edge" bpmnElement="toSecond"><di:waypoint x="500" y="230"/><di:waypoint x="595" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSecondRoute-edge" bpmnElement="toSecondRoute"><di:waypoint x="695" y="230"/><di:waypoint x="790" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="secondToReject-edge" bpmnElement="secondToReject"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApply-edge" bpmnElement="toApply"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="appliedEnd-edge" bpmnElement="appliedEnd"><di:waypoint x="1035" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectedEnd-edge" bpmnElement="rejectedEnd"><di:waypoint x="1035" y="350"/><di:waypoint x="1137" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="firstExpires-edge" bpmnElement="firstExpires"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="470"/><di:waypoint x="425" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="secondExpires-edge" bpmnElement="secondExpires"><di:waypoint x="631" y="288"/><di:waypoint x="631" y="470"/><di:waypoint x="425" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expiredEnd-edge" bpmnElement="expiredEnd"><di:waypoint x="525" y="470"/><di:waypoint x="627" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="applyToReject-edge" bpmnElement="applyToReject"><di:waypoint x="971" y="168"/><di:waypoint x="971" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectToFailed-edge" bpmnElement="rejectToFailed"><di:waypoint x="971" y="408"/><di:waypoint x="971" y="590"/><di:waypoint x="1137" y="590"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expireToFailed-edge" bpmnElement="expireToFailed"><di:waypoint x="461" y="528"/><di:waypoint x="461" y="590"/><di:waypoint x="1137" y="590"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '46bad8efe9466b62459f8ea9c833a54d6c1496e6d4b75590033378e65ef17706', 4, 90,
        '["jube.decision.apply","jube.decision.expire","jube.decision.reject"]', '[]', '[]', NULL, 2,
        now() at time zone 'utc', 'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('f67ef8df-5cc8-95d3-de65-09849c335cc7', 'approval-review', 1, 2, 'Approve a change',
        'One person other than the maker reviews a change to a model and approves or rejects it. The approve step records the approval as each reviewer, through the ordinary approval service, so it refuses a maker, someone without the approval permission and a stale version. Seven days without a review ends the process and leaves the change waiting for ordinary approval.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="approval-review-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="approval-review" name="Approve a change" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: One person other than the maker reviews a change to a model and approves or rejects it.
Starts when: A change to a model is sent for approval and a binding on the model starts this process for it.
Produces: The change is approved, rejected, or left for ordinary approval after seven days without a review.
        Owner : People holding the Administrator or Process Reviewer role review it.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Sent for approval"><bpmn : documentation>A change to a model is sent
        for approval and a binding on the model starts this process for it.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "review" name = "Review the change" camunda : candidateGroups=
        "Administrator,Process Reviewer"><bpmn : documentation>Check the change and its version.Approve it if it should
        go live, or reject it and say why.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><
        camunda : property name = "jube.differentPerson" value = "true" /><camunda : property name = "jube.due" value =
        "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "timeout" name = "P7D" attachedToRef= "review"><bpmn : documentation>Waits seven
        days for the review.If nobody has reviewed the change by then it is left for ordinary approval.</ bpmn :
        documentation><bpmn : timerEventDefinition><bpmn : timeDuration>P7D</ bpmn : timeDuration></ bpmn :
        timerEventDefinition></ bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "route" name = "Rejected?" default = "toApprove"><bpmn : documentation>Decides
        whether the reviewer rejected the change.A rejection goes to Reject, anything else is approved.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="approve" name="Approve" camunda:type="external" camunda:topic="jube.approval.approve"><bpmn:documentation>Records the approval as each reviewer,
        through the ordinary approval service, so a stale version or a maker is refused.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="approveFailed" attachedToRef="approve"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="reject" name="Reject" camunda:type="external" camunda:topic="jube.approval.reject"><bpmn:documentation>Rejects the change through the ordinary approval service.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="rejectFailed" attachedToRef="reject"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneApproved" name="Approved"><bpmn:documentation>The change was approved and is now in force.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Rejected"><bpmn:documentation>The change was rejected and stays as it was.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneWaiting" name="Left for ordinary approval"><bpmn:documentation>Nobody reviewed the change in seven days,
        so the process ends and the change waits for ordinary approval.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Could not settle"><bpmn:documentation>The rejection could not be recorded, so the process stops here and an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toReview" sourceRef="start" targetRef="review"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="review" targetRef="route"/>
<bpmn:sequenceFlow id="toReject" sourceRef="route" targetRef="reject" name="Rejected"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApprove" sourceRef="route" targetRef="approve" name="Approved"/>
<bpmn:sequenceFlow id="approvedEnd" sourceRef="approve" targetRef="doneApproved"/>
<bpmn:sequenceFlow id="rejectedEnd" sourceRef="reject" targetRef="doneRejected"/>
<bpmn:sequenceFlow id="toWaiting" sourceRef="timeout" targetRef="doneWaiting"/>
<bpmn:sequenceFlow id="approveToReject" sourceRef="approveFailed" targetRef="reject"/>
<bpmn:sequenceFlow id="rejectToFailed" sourceRef="rejectFailed" targetRef="doneFailed"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="approval-review-diagram"><bpmndi:BPMNPlane id="approval-review-plane" bpmnElement="approval-review">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="timeout-shape" bpmnElement="timeout"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="450" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approve-shape" bpmnElement="approve"><dc:Bounds x="595" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approveFailed-shape" bpmnElement="approveFailed"><dc:Bounds x="613" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reject-shape" bpmnElement="reject"><dc:Bounds x="595" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rejectFailed-shape" bpmnElement="rejectFailed"><dc:Bounds x="613" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApproved-shape" bpmnElement="doneApproved"><dc:Bounds x="797" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneWaiting-shape" bpmnElement="doneWaiting"><dc:Bounds x="287" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="797" y="572" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="355" y="230"/><di:waypoint x="450" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReject-edge" bpmnElement="toReject"><di:waypoint x="500" y="230"/><di:waypoint x="547" y="230"/><di:waypoint x="547" y="350"/><di:waypoint x="595" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprove-edge" bpmnElement="toApprove"><di:waypoint x="500" y="230"/><di:waypoint x="547" y="230"/><di:waypoint x="547" y="110"/><di:waypoint x="595" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="approvedEnd-edge" bpmnElement="approvedEnd"><di:waypoint x="695" y="110"/><di:waypoint x="797" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectedEnd-edge" bpmnElement="rejectedEnd"><di:waypoint x="695" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWaiting-edge" bpmnElement="toWaiting"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="470"/><di:waypoint x="287" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="approveToReject-edge" bpmnElement="approveToReject"><di:waypoint x="631" y="168"/><di:waypoint x="631" y="350"/><di:waypoint x="595" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectToFailed-edge" bpmnElement="rejectToFailed"><di:waypoint x="631" y="408"/><di:waypoint x="631" y="590"/><di:waypoint x="797" y="590"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '50d6778aefae75c9199e50f60e05bc0261ddf5410d23bc9f66b82097352a9214', 4, 90,
        '["jube.approval.approve","jube.approval.reject"]', '[]', '[]', NULL, 3, now() at time zone 'utc',
        'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('38c0a289-24c4-14c7-cd67-4e44e404d753', 'escalate-on-breach', 1, 1, 'Escalate on breach',
        'When a case checklist item misses its service level, a task for the Administrator or Process Reviewer role to review the breach, due in four working hours. Start it from the case checklist SLA breached event.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="escalate-on-breach-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="escalate-on-breach" name="Escalate on breach" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure someone looks at a case checklist item that has missed its service level.
Starts when: A case checklist item breaches its service level and a hook starts this process.
Produces: A recorded review that either resolved the breach or escalated it to a supervisor.
Owner: People holding the Administrator or Process Reviewer role review it within four working hours.</bpmn:documentation>
<bpmn:startEvent id="start" name="Service level missed"><bpmn:documentation>A case checklist item breaches its service level and a hook starts this process.</bpmn:documentation></bpmn:startEvent>
<bpmn:userTask id="review" name="Review the breach" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>A case checklist item has missed its service level. Find out why, then
        choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over.</ bpmn :
        documentation><bpmn : extensionElements><camunda : properties><camunda : property name = "jube.outcomes" value =
        "resolved:Breach resolved|escalate:Escalate to a supervisor" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "escalate" /><camunda : property name = "jube.dueBusiness" value = "PT4H" /></
        camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Escalate?" default = "toDone"><bpmn : documentation>Decides
        whether the reviewer chose to escalate.Escalate goes to a supervisor, anything else ends as reviewed.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="done" name="Reviewed"><bpmn:documentation>The reviewer found the breach resolved, so nothing more is needed.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="escalated" name="Escalated"><bpmn:documentation>The reviewer escalated the breach.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toReview" sourceRef="start" targetRef="review"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="review" targetRef="route"/>
<bpmn:sequenceFlow id="toDone" sourceRef="route" targetRef="done" name="Resolved"/>
<bpmn:sequenceFlow id="toEscalated" sourceRef="route" targetRef="escalated" name="Escalate"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'escalate'</bpmn:conditionExpression></bpmn:sequenceFlow>
</bpmn:process>
<bpmndi:BPMNDiagram id="escalate-on-breach-diagram"><bpmndi:BPMNPlane id="escalate-on-breach-plane" bpmnElement="escalate-on-breach">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="255" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="450" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="done-shape" bpmnElement="done"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="escalated-shape" bpmnElement="escalated"><dc:Bounds x="627" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="153" y="110"/><di:waypoint x="255" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="355" y="110"/><di:waypoint x="450" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDone-edge" bpmnElement="toDone"><di:waypoint x="500" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEscalated-edge" bpmnElement="toEscalated"><di:waypoint x="500" y="110"/><di:waypoint x="563" y="110"/><di:waypoint x="563" y="230"/><di:waypoint x="627" y="230"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'ada00aee2f341a7cdda7bf15255552f84bf005ca8e9869992e2bf32648ac57b8', 4, 90,
        '[]', '[]', '[]', NULL, 4, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('d8b0ddd5-c469-da7a-def8-6753a21dcc17', 'request-information', 1, 1, 'Request information',
        'A task to ask for information about a case, then waiting for the reply: a message named information-received starts a review of the reply, and three days of silence start a task to chase it. Start it by hand on a case and correlate the message with a hook.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="request-information-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:message id="informationReceived" name="information-received"/><bpmn:process id="request-information" name="Request information" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Asks for information about a case and makes sure the reply is read, or chased if it never
        comes.
        Starts when : A person starts it by hand on a case.A hook that correlates the message information - received
        delivers the reply.
        Produces : A reviewed reply, or a chase task after three days of silence.
        Owner : The person who started it asks, and anyone holding the Administrator or Process Reviewer role reviews.</
        bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Information needed"><bpmn : documentation>A person starts it by hand
        on a case.A hook that correlates the message information - received delivers the reply.</ bpmn : documentation><
        / bpmn : startEvent>
           <bpmn : userTask id= "ask" name = "Ask for the information" camunda : candidateGroups=
        "Administrator,Process Reviewer"><bpmn : documentation>Contact the person who holds the information,
        record what you asked for and when in a case note, then press Done.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.due" value = "P1D" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : eventBasedGateway id= "wait" name = "Reply?"><bpmn : documentation>Waits for whichever happens first
        : the reply message arrives, or three days pass in silence.</ bpmn : documentation></ bpmn : eventBasedGateway>
           <bpmn : intermediateCatchEvent id= "replied" name = "Reply received"><bpmn : documentation>The process
        carries on as soon as the reply arrives, which is the information-received message sent when a note is added to the case.</bpmn:documentation><bpmn:messageEventDefinition messageRef="informationReceived"/></bpmn:intermediateCatchEvent>
<bpmn:intermediateCatchEvent id="silence" name="3 days"><bpmn:documentation>Waits three days for the reply. If none has arrived by then the information is chased.</bpmn:documentation><bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>
<bpmn:userTask id="review" name="Review the reply" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>Read the reply that arrived as a case note and decide whether it answers the question, then
        choose one outcome.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property
        name = "jube.outcomes" value = "satisfied:The reply answers the question|unsatisfied:It does not" /><camunda :
        property name = "jube.due" value = "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn :
        userTask>
           <bpmn : exclusiveGateway id= "reviewRoute" name = "Answered?" default = "repliedEnd"><bpmn : documentation>
        Decides whether the reply answers the question.If it does not, the information is chased.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="chase" name="Chase the information" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>The reply is overdue. Contact the person again and record it in a case note, then
        press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.due" value = "P1D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : endEvent id= "doneReplied" name = "Reviewed"><bpmn : documentation>The reply was checked and no
        further chase is needed.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneChased" name = "Chased"><bpmn : documentation>Three days passed without a reply and
        the chase task was done, so the process ends.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toAsk" sourceRef="start" targetRef="ask"/>
<bpmn:sequenceFlow id="toWait" sourceRef="ask" targetRef="wait"/>
<bpmn:sequenceFlow id="toReplied" sourceRef="wait" targetRef="replied"/>
<bpmn:sequenceFlow id="toSilence" sourceRef="wait" targetRef="silence"/>
<bpmn:sequenceFlow id="toReview" sourceRef="replied" targetRef="review"/>
<bpmn:sequenceFlow id="toChase" sourceRef="silence" targetRef="chase"/>
<bpmn:sequenceFlow id="toReviewRoute" sourceRef="review" targetRef="reviewRoute"/>
<bpmn:sequenceFlow id="repliedEnd" sourceRef="reviewRoute" targetRef="doneReplied" name="Answered"/>
<bpmn:sequenceFlow id="toChaseAgain" sourceRef="reviewRoute" targetRef="chase" name="Not answered"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'unsatisfied'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="chasedEnd" sourceRef="chase" targetRef="doneChased"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="request-information-diagram"><bpmndi:BPMNPlane id="request-information-plane" bpmnElement="request-information">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="ask-shape" bpmnElement="ask"><dc:Bounds x="255" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="wait-shape" bpmnElement="wait" isMarkerVisible="true"><dc:Bounds x="450" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="replied-shape" bpmnElement="replied"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="silence-shape" bpmnElement="silence"><dc:Bounds x="627" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reviewRoute-shape" bpmnElement="reviewRoute" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="chase-shape" bpmnElement="chase"><dc:Bounds x="1105" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneReplied-shape" bpmnElement="doneReplied"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneChased-shape" bpmnElement="doneChased"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toAsk-edge" bpmnElement="toAsk"><di:waypoint x="153" y="110"/><di:waypoint x="255" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWait-edge" bpmnElement="toWait"><di:waypoint x="355" y="110"/><di:waypoint x="450" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReplied-edge" bpmnElement="toReplied"><di:waypoint x="500" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSilence-edge" bpmnElement="toSilence"><di:waypoint x="500" y="110"/><di:waypoint x="563" y="110"/><di:waypoint x="563" y="230"/><di:waypoint x="627" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="663" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChase-edge" bpmnElement="toChase"><di:waypoint x="663" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReviewRoute-edge" bpmnElement="toReviewRoute"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="repliedEnd-edge" bpmnElement="repliedEnd"><di:waypoint x="1010" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChaseAgain-edge" bpmnElement="toChaseAgain"><di:waypoint x="1010" y="110"/><di:waypoint x="1057" y="110"/><di:waypoint x="1057" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="chasedEnd-edge" bpmnElement="chasedEnd"><di:waypoint x="1205" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '100fb4821aed941f479aa7e8ec97b5b5f33d93a92ffb2ed77a9a687d1109ad58', 4, 90,
        '[]', '[]', '[]', NULL, 5, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('be88ebbf-50fc-bb0b-2a97-cfc56225eb45', 'triage-new-case', 1, 1, 'Triage a new case',
        'Looks up the review queue for a new case in the review_routing decision table, which routes by priority, and creates a review task with a shorter due time for senior cases. Start it from the case created event.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="triage-new-case-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="triage-new-case" name="Triage a new case" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure every new case gets a review task, sooner for senior cases.
Starts when: A case is created and a hook starts this process.
Produces: A recorded review of the case by the right queue.
Owner: People holding the Administrator or Process Reviewer role review it.</bpmn:documentation>
<bpmn:startEvent id="start" name="Case created"><bpmn:documentation>A case is created and a hook starts this process.</bpmn:documentation></bpmn:startEvent>
<bpmn:businessRuleTask id="route" name="Find the queue" camunda:decisionRef="review_routing" camunda:decisionRefBinding="latest" camunda:mapDecisionResult="singleEntry" camunda:resultVariable="queue"><bpmn:documentation>Looks the case priority up in the review routing decision table to find which queue should review it.</bpmn:documentation></bpmn:businessRuleTask>
<bpmn:exclusiveGateway id="split" name="Senior?" default="toStandard"><bpmn:documentation>Decides from the review queue the routing table named. Senior goes to a senior review,
        anything else to a standard review.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="senior" name="Senior review" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>This is a senior case. Review it now,
        decide what happens next and record the decision in a case note, then press Done.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.due" value = "PT2H" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : userTask id= "standard" name = "Review" camunda : candidateGroups= "Administrator,Process Reviewer"><
        bpmn : documentation>Review the case, decide what happens next and record the decision in a case note, then
        press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.due" value = "P1D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : endEvent id= "doneSenior" name = "Reviewed"><bpmn : documentation>The senior review was done.</ bpmn
        : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneStandard" name = "Reviewed"><bpmn : documentation>The standard review was done.</
        bpmn : documentation></ bpmn : endEvent>
           <bpmn : sequenceFlow id= "toRoute" sourceRef= "start" targetRef= "route" />
           <bpmn : sequenceFlow id= "toSplit" sourceRef= "route" targetRef= "split" />
           <bpmn : sequenceFlow id= "toSenior" sourceRef= "split" targetRef= "senior" name = "Senior"><bpmn :
        conditionExpression xsi : type = "bpmn:tFormalExpression">not empty queue and queue eq 'senior'</ bpmn :
        conditionExpression></ bpmn : sequenceFlow>
           <bpmn : sequenceFlow id= "toStandard" sourceRef= "split" targetRef= "standard" name = "Standard" />
           <bpmn : sequenceFlow id= "seniorEnd" sourceRef= "senior" targetRef= "doneSenior" />
           <bpmn : sequenceFlow id= "standardEnd" sourceRef= "standard" targetRef= "doneStandard" />
           </ bpmn : process>
           <bpmndi : BPMNDiagram id= "triage-new-case-diagram"><bpmndi : BPMNPlane id= "triage-new-case-plane"
        bpmnElement= "triage-new-case">
           <bpmndi : BPMNShape id= "start-shape" bpmnElement= "start"><dc : Bounds x= "117" y= "92" width= "36" height=
        "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "route-shape" bpmnElement= "route"><dc : Bounds x= "255" y= "70" width= "100" height=
        "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "split-shape" bpmnElement= "split" isMarkerVisible= "true"><dc : Bounds x= "450" y=
        "85" width= "50" height= "50" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "senior-shape" bpmnElement= "senior"><dc : Bounds x= "595" y= "70" width= "100"
        height= "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "standard-shape" bpmnElement= "standard"><dc : Bounds x= "595" y= "190" width= "100"
        height= "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "doneSenior-shape" bpmnElement= "doneSenior"><dc : Bounds x= "797" y= "92" width=
        "36" height= "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "doneStandard-shape" bpmnElement= "doneStandard"><dc : Bounds x= "797" y= "212" width=
        "36" height= "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNEdge id= "toRoute-edge" bpmnElement= "toRoute"><di : waypoint x= "153" y= "110" /><di :
        waypoint x= "255" y= "110" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "toSplit-edge" bpmnElement= "toSplit"><di : waypoint x= "355" y= "110" /><di :
        waypoint x= "450" y= "110" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "toSenior-edge" bpmnElement= "toSenior"><di : waypoint x= "500" y= "110" /><di :
        waypoint x= "595" y= "110" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "toStandard-edge" bpmnElement= "toStandard"><di : waypoint x= "500" y= "110" /><di :
        waypoint x= "547" y= "110" /><di : waypoint x= "547" y= "230" /><di : waypoint x= "595" y= "230" /></ bpmndi :
        BPMNEdge>
           <bpmndi : BPMNEdge id= "seniorEnd-edge" bpmnElement= "seniorEnd"><di : waypoint x= "695" y= "110" /><di :
        waypoint x= "797" y= "110" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "standardEnd-edge" bpmnElement= "standardEnd"><di : waypoint x= "695" y= "230" /><di :
        waypoint x= "797" y= "230" /></ bpmndi : BPMNEdge>
           </ bpmndi : BPMNPlane></ bpmndi : BPMNDiagram>
           </ bpmn : definitions>$jube_default_process$,
        'c82e7adc9b81cbd64acd9acf164d9aa812230413c16f9af4f457fa99ce1e9c79', 4, 90, '[]', '[]', '["review_routing"]',
        NULL, 6, now() at time zone 'utc', 'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('9cf88d22-c5f7-a184-9b68-2f21573934a7', 'platform-health-review', 1, 1, 'Platform health review',
        'Asks the Process Observer agent for the health of the process engine as this tenant can see it. The agent''s reply must begin with VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, and anything else is treated as DEGRADED. OK ends the process. Otherwise a task for the Administrator or Process Reviewer role to read the summary, due in thirty minutes; CRITICAL also emails first. Silence for thirty minutes, or the escalate outcome, emails and ends as Escalated. Start it from a case with Start a process, which asks for the email address or addresses to tell and passes them to the process as the text variable to; the prompt to the agent is fixed in the diagram. Needs Ask Jooby enabled.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="platform-health-review-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="platform-health-review" name="Platform health review" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Asks an Ask Jooby agent for the health of the platform and makes sure a person sees any problem.
Starts when: A person starts it from a case with Start a process, naming who to tell if there is a problem.
Produces: No action needed, an acknowledged or false alarm review, or an escalation emailed to engineering.
        Owner : People holding the Administrator or Process Reviewer role review any problem within thirty minutes.</
        bpmn : documentation>
           <bpmn : extensionElements><camunda : properties><camunda : property name = "jube.startForm" value =
        "7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47" /><camunda : property name = "jube.startFormVariables" value = "to=to"
        /></ camunda : properties></ bpmn : extensionElements>
           <bpmn : startEvent id= "start" name = "Health check requested"><bpmn : documentation>A person starts it from
        a case with Start a process, naming who to tell if there is a problem.</bpmn:documentation></bpmn:startEvent>
<bpmn:serviceTask id="assess" name="Assess the platform" camunda:type="external" camunda:topic="jube.agent.process-observer"><bpmn:documentation>Asks the Process Observer agent to review the engine,
        its task backlog, event queue and step outcomes, and to begin its reply with a verdict of OK, DEGRADED or
                                                                                                      CRITICAL. < /
                                                                                                      bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="prompt">Review the health of the process engine for this tenant now: whether the engine answers,
        the external task backlog and the oldest wait per topic, the event queue and its dead letters, and the step
        outcomes of the last day.Reply with one first line of exactly VERDICT : OK,
        VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.</ camunda : inputParameter></
        camunda : inputOutput></ bpmn : extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "assessFailed" attachedToRef= "assess"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:exclusiveGateway id="route" name="Verdict?" default="toReview"><bpmn:documentation>Decides from the agent&apos;
s
verdict. OK ends the process, CRITICAL emails engineering first, and anything else goes to a person to review.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneOk" name="No action needed"><bpmn:documentation>The platform is healthy, so no action is needed.</bpmn:documentation></bpmn:endEvent>
<bpmn:serviceTask id="tellCritical" name="Tell engineering it is critical" camunda:type="external" camunda:topic="jube.notify.email"><bpmn:documentation>Emails the people named when the process was started to say the platform review found a critical problem.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="subject">Jube platform health review: CRITICAL</camunda:inputParameter><camunda:inputParameter name="body">The platform health review found a critical problem. Open My process tasks in Jube and read the summary.</camunda:inputParameter></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="tellCriticalFailed" attachedToRef="tellCritical"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="review" name="Review the platform summary" camunda:candidateGroups="Administrator,Process Reviewer"><bpmn:documentation>Read the evidence. Fix what you can, then say what you did.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.outcomes" value="acknowledged:Acknowledged|escalate:Escalate to engineering|falsealarm:False alarm"/><camunda:property name="jube.outcomeNeedsReason" value="escalate,falsealarm"/><camunda:property name="jube.due" value="PT30M"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:boundaryEvent id="reviewTimeout" name="PT30M" attachedToRef="review"><bpmn:documentation>Waits thirty minutes for a person to review the summary. If nobody has, it is escalated.</bpmn:documentation><bpmn:timerEventDefinition><bpmn:timeDuration>PT30M</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>
<bpmn:exclusiveGateway id="reviewRoute" name="Escalate?" default="toAcknowledged"><bpmn:documentation>Decides from the reviewer&apos;s
outcome. Escalate emails engineering, false alarm ends as a false alarm, and anything else ends as acknowledged.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneAcknowledged" name="Acknowledged"><bpmn:documentation>The summary was read and acknowledged.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFalseAlarm" name="False alarm"><bpmn:documentation>The summary was read and judged a false alarm.</bpmn:documentation></bpmn:endEvent>
<bpmn:serviceTask id="tellEscalated" name="Tell engineering it is escalated" camunda:type="external" camunda:topic="jube.notify.email"><bpmn:documentation>Emails the people named when the process was started to say the review was escalated or went unanswered.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="subject">Jube platform health review escalated</camunda:inputParameter><camunda:inputParameter name="body">A platform health review was escalated or went unanswered for thirty minutes. Open My process tasks in Jube and read the summary.</camunda:inputParameter></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="tellEscalatedFailed" attachedToRef="tellEscalated"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneEscalated" name="Escalated"><bpmn:documentation>The review was escalated and engineering was told.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneNotTold" name="Escalated but not emailed"><bpmn:documentation>The review was escalated but the email could not be sent.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toAssess" sourceRef="start" targetRef="assess"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="assess" targetRef="route"/>
<bpmn:sequenceFlow id="assessToReview" sourceRef="assessFailed" targetRef="review"/>
<bpmn:sequenceFlow id="toOk" sourceRef="route" targetRef="doneOk" name="OK"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_verdict and assess_verdict eq 'OK'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toCritical" sourceRef="route" targetRef="tellCritical" name="Critical"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_verdict and assess_verdict eq 'CRITICAL'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toReview" sourceRef="route" targetRef="review" name="Degraded or unclear"/>
<bpmn:sequenceFlow id="criticalToReview" sourceRef="tellCritical" targetRef="review"/>
<bpmn:sequenceFlow id="criticalFailedToReview" sourceRef="tellCriticalFailed" targetRef="review"/>
<bpmn:sequenceFlow id="toTimeoutEscalation" sourceRef="reviewTimeout" targetRef="tellEscalated"/>
<bpmn:sequenceFlow id="toReviewRoute" sourceRef="review" targetRef="reviewRoute"/>
<bpmn:sequenceFlow id="toEscalate" sourceRef="reviewRoute" targetRef="tellEscalated" name="Escalate"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'escalate'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toFalseAlarm" sourceRef="reviewRoute" targetRef="doneFalseAlarm" name="False alarm"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty review_outcome and review_outcome eq 'falsealarm'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toAcknowledged" sourceRef="reviewRoute" targetRef="doneAcknowledged" name="Acknowledged"/>
<bpmn:sequenceFlow id="escalatedEnd" sourceRef="tellEscalated" targetRef="doneEscalated"/>
<bpmn:sequenceFlow id="escalatedFailedEnd" sourceRef="tellEscalatedFailed" targetRef="doneNotTold"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="platform-health-review-diagram"><bpmndi:BPMNPlane id="platform-health-review-plane" bpmnElement="platform-health-review">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assess-shape" bpmnElement="assess"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assessFailed-shape" bpmnElement="assessFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="450" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneOk-shape" bpmnElement="doneOk"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="tellCritical-shape" bpmnElement="tellCritical"><dc:Bounds x="595" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="tellCriticalFailed-shape" bpmnElement="tellCriticalFailed"><dc:Bounds x="613" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="765" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reviewTimeout-shape" bpmnElement="reviewTimeout"><dc:Bounds x="783" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reviewRoute-shape" bpmnElement="reviewRoute" isMarkerVisible="true"><dc:Bounds x="960" y="325" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneAcknowledged-shape" bpmnElement="doneAcknowledged"><dc:Bounds x="1137" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFalseAlarm-shape" bpmnElement="doneFalseAlarm"><dc:Bounds x="1137" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="tellEscalated-shape" bpmnElement="tellEscalated"><dc:Bounds x="1105" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="tellEscalatedFailed-shape" bpmnElement="tellEscalatedFailed"><dc:Bounds x="1123" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneEscalated-shape" bpmnElement="doneEscalated"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneNotTold-shape" bpmnElement="doneNotTold"><dc:Bounds x="1307" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toAssess-edge" bpmnElement="toAssess"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="355" y="230"/><di:waypoint x="450" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="assessToReview-edge" bpmnElement="assessToReview"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toOk-edge" bpmnElement="toOk"><di:waypoint x="500" y="230"/><di:waypoint x="563" y="230"/><di:waypoint x="563" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCritical-edge" bpmnElement="toCritical"><di:waypoint x="500" y="230"/><di:waypoint x="595" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="500" y="230"/><di:waypoint x="632" y="230"/><di:waypoint x="632" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="criticalToReview-edge" bpmnElement="criticalToReview"><di:waypoint x="695" y="230"/><di:waypoint x="730" y="230"/><di:waypoint x="730" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="criticalFailedToReview-edge" bpmnElement="criticalFailedToReview"><di:waypoint x="631" y="288"/><di:waypoint x="631" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTimeoutEscalation-edge" bpmnElement="toTimeoutEscalation"><di:waypoint x="801" y="408"/><di:waypoint x="801" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReviewRoute-edge" bpmnElement="toReviewRoute"><di:waypoint x="865" y="350"/><di:waypoint x="960" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEscalate-edge" bpmnElement="toEscalate"><di:waypoint x="1010" y="350"/><di:waypoint x="1057" y="350"/><di:waypoint x="1057" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFalseAlarm-edge" bpmnElement="toFalseAlarm"><di:waypoint x="1010" y="350"/><di:waypoint x="1073" y="350"/><di:waypoint x="1073" y="470"/><di:waypoint x="1137" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAcknowledged-edge" bpmnElement="toAcknowledged"><di:waypoint x="1010" y="350"/><di:waypoint x="1137" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="escalatedEnd-edge" bpmnElement="escalatedEnd"><di:waypoint x="1205" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="escalatedFailedEnd-edge" bpmnElement="escalatedFailedEnd"><di:waypoint x="1141" y="288"/><di:waypoint x="1141" y="110"/><di:waypoint x="1307" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'e934cd092d7c700d0f59986442e755d76038f36572ce639cd51e15a79cf449d5', 4, 90, '["jube.agent.process-observer","jube.notify.email"]', '[]', '[]', NULL, 7, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('349c5be8-0cdc-7019-3237-818d5d73de47', 'review_routing', 2, NULL, 'Review routing',
        'A decision table that names the review queue for a case from its priority: 4 and above is senior, everything else standard. Edit the table to match the tenant, then submit and approve it.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<definitions xmlns="https://www.omg.org/spec/DMN/20191111/MODEL/"
  xmlns:camunda="http://camunda.org/schema/1.0/dmn" id="review-routing" name="Review routing"
  namespace="http://jube.io/process/library">
  <decision id="review_routing" name="Review routing" camunda:historyTimeToLive="90">
    <decisionTable id="reviewRoutingTable" hitPolicy="FIRST">
      <input id="priorityInput" label="Priority">
        <inputExpression id="priorityExpression" typeRef="integer"><text>priority</text></inputExpression>
      </input>
      <output id="queueOutput" name="queue" typeRef="string"/>
      <rule id="senior"><inputEntry id="seniorInput"><text>&gt;
= 4</text></inputEntry>
        <outputEntry id="seniorOutput"><text>"senior"</text></outputEntry></rule>
      <rule id="standard"><inputEntry id="standardInput"><text></text></inputEntry>
        <outputEntry id="standardOutput"><text>"standard"</text></outputEntry></rule>
    </decisionTable>
  </decision>
</definitions>$jube_default_process$, '8b785d4c9497e3c51709d07bad3dac072678f228c1f18615740bb19187ccf71b', 4, 90, '[]', '[]', '[]', NULL, 8, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('bece8f78-6ce4-c145-8ae4-7fe7e471667e', 'sanctions-hit-adjudication', 1, 1, 'Adjudicate a sanctions hit',
        'A person decides whether a possible sanctions match is real. A confirmed match is checked by a second person, and a request for more information is recorded. Start it by hand on a case that carries a screening hit.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="sanctions-hit-adjudication-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="sanctions-hit-adjudication" name="Adjudicate a sanctions hit" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Decides whether a possible sanctions match is real, with a second person confirming any
        match.
        Starts when : A person starts it by hand on a case that carries a screening hit.
        Produces : A cleared hit, a confirmed match handed to compliance, or a request for more information.
        Owner : Analysts adjudicate within four working hours and a supervisor confirms any match.</ bpmn :
        documentation>
           <bpmn : startEvent id= "start" name = "Hit raised"><bpmn : documentation>A person starts it by hand on a case
        that carries a screening hit.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "gather" name = "Read the case summary" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSummaryGet"><bpmn : documentation>Reads the summary of the case so the adjudicator starts with
        the facts in front of them.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda :
        inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "gatherFailed" attachedToRef= "gather"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="adjudicate" name="Adjudicate the hit" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Compare the name,
        date of birth and country on the hit with the customer on the case.Choose Not the sanctioned party if they
        differ, Confirmed match if they agree, or Need more information, and say why.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.outcomes" value =
        "clear:Not the sanctioned party|match:Confirmed match|more:Need more information" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "clear,match,more" /><camunda : property name = "jube.dueBusiness" value =
        "PT4H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Decision?" default = "toCleared"><bpmn : documentation>Decides
        from the adjudicator & apos;
s
choice. A confirmed match goes to a second person, a request for more information ends the process, and anything else is cleared.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="confirm" name="Confirm the match" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>A colleague has confirmed a sanctions match. Check their reasoning and the evidence on the case, then choose Match confirmed or Not a match, and say why. You must be a different person from the adjudicator.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.differentPerson" value="true"/><camunda:property name="jube.outcomes" value="confirmed:Match confirmed|overturned:Not a match"/><camunda:property name="jube.outcomeNeedsReason" value="confirmed,overturned"/><camunda:property name="jube.due" value="PT2H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="confirmRoute" name="Confirmed?" default="toConfirmed"><bpmn:documentation>Decides whether the second person agreed. Overturned ends as cleared, anything else is a confirmed match.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneConfirmed" name="Match confirmed, hand to compliance"><bpmn:documentation>The match was confirmed by a second person and the case is handed to compliance.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneOverturned" name="Cleared after a second look"><bpmn:documentation>A second person looked again and found it is not a match, so the hit is cleared.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneCleared" name="Cleared as not the sanctioned party"><bpmn:documentation>The analyst decided the customer is not the sanctioned party, so the hit is cleared.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneMore" name="More information needed"><bpmn:documentation>The analyst could not decide and asked for more information on the case.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="adjudicate"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toAdjudicate" sourceRef="gather" targetRef="adjudicate"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="adjudicate" targetRef="route"/>
<bpmn:sequenceFlow id="toConfirm" sourceRef="route" targetRef="confirm" name="Confirmed match"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty adjudicate_outcome and adjudicate_outcome eq 'match'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toMore" sourceRef="route" targetRef="doneMore" name="Need more information"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty adjudicate_outcome and adjudicate_outcome eq 'more'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toCleared" sourceRef="route" targetRef="doneCleared" name="Not the sanctioned party"/>
<bpmn:sequenceFlow id="toConfirmRoute" sourceRef="confirm" targetRef="confirmRoute"/>
<bpmn:sequenceFlow id="toOverturned" sourceRef="confirmRoute" targetRef="doneOverturned" name="Not a match"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty confirm_outcome and confirm_outcome eq 'overturned'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toConfirmed" sourceRef="confirmRoute" targetRef="doneConfirmed" name="Match confirmed"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="sanctions-hit-adjudication-diagram"><bpmndi:BPMNPlane id="sanctions-hit-adjudication-plane" bpmnElement="sanctions-hit-adjudication">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="adjudicate-shape" bpmnElement="adjudicate"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="confirm-shape" bpmnElement="confirm"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="confirmRoute-shape" bpmnElement="confirmRoute" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneConfirmed-shape" bpmnElement="doneConfirmed"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneOverturned-shape" bpmnElement="doneOverturned"><dc:Bounds x="1137" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneCleared-shape" bpmnElement="doneCleared"><dc:Bounds x="797" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneMore-shape" bpmnElement="doneMore"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAdjudicate-edge" bpmnElement="toAdjudicate"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toConfirm-edge" bpmnElement="toConfirm"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toMore-edge" bpmnElement="toMore"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCleared-edge" bpmnElement="toCleared"><di:waypoint x="670" y="230"/><di:waypoint x="797" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toConfirmRoute-edge" bpmnElement="toConfirmRoute"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toOverturned-edge" bpmnElement="toOverturned"><di:waypoint x="1010" y="110"/><di:waypoint x="1073" y="110"/><di:waypoint x="1073" y="230"/><di:waypoint x="1137" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toConfirmed-edge" bpmnElement="toConfirmed"><di:waypoint x="1010" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '9c00430a9524b535b7de7b58fb935b8ce0a93b3fd59482a8ee821e761e87cb75', 4, 90, '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 9, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('797d7c6c-0687-2748-172c-8b0d7562c9a0', 'source-of-funds-request', 1, 1, 'Request the source of funds',
        'Asks the customer to evidence where funds came from, waits for the reply or chases after five days, then a person assesses whether the source is explained. A case note wakes it through the Information received hook.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="source-of-funds-request-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:message id="informationReceived" name="information-received"/><bpmn:process id="source-of-funds-request" name="Request the source of funds" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Asks the customer to evidence where funds came from and makes sure the reply is assessed or chased.
Starts when: A person starts it by hand on a case. A case note wakes it through the Information received hook.
Produces: An accepted source of funds, a referral to the reporting officer, or a chase task after five days of silence.
        Owner : Analysts ask and chase, and a supervisor assesses the evidence.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Source of funds needed"><bpmn : documentation>A person starts it by
        hand on a case.A case note wakes it through the Information received hook.</ bpmn : documentation></ bpmn :
        startEvent>
           <bpmn : userTask id= "ask" name = "Send the request" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Write to the customer asking for
        evidence of where the funds came from, such as payslips,
        a sale contract or statements. Record what you asked for and when in a case note, then press Done.</ bpmn :
        documentation><bpmn : extensionElements><camunda : properties><camunda : property name = "jube.due" value =
        "P1D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : eventBasedGateway id= "wait" name = "Reply?"><bpmn : documentation>Waits for whichever happens first
        : a case note records the reply, or five days pass in silence.</ bpmn : documentation></ bpmn :
        eventBasedGateway>
           <bpmn : intermediateCatchEvent id= "replied" name = "Evidence received"><bpmn : documentation>The process
        carries on as soon as the customer sends the evidence.</ bpmn : documentation><bpmn : messageEventDefinition
        messageRef= "informationReceived" /></ bpmn : intermediateCatchEvent>
           <bpmn : intermediateCatchEvent id= "silence" name = "5 days"><bpmn : documentation>Waits five days for the
        evidence.If none has arrived by then the customer is chased.</ bpmn : documentation><bpmn :
        timerEventDefinition><bpmn : timeDuration>P5D</ bpmn : timeDuration></ bpmn : timerEventDefinition></ bpmn :
        intermediateCatchEvent>
           <bpmn : serviceTask id= "similar" name = "Look for similar cases" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSimilarityGet"><bpmn : documentation>Finds cases that look like this one so the assessor can see
        how earlier ones were settled.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda
        : inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "similarFailed" attachedToRef= "similar"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="assess" name="Assess the evidence" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Read the evidence recorded on the case and the similar cases. Choose Source explained if it accounts for the funds, or
        Not explained and say what is missing.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><
        camunda : property name = "jube.outcomes" value = "explained:Source explained|unexplained:Not explained" /><
        camunda : property name = "jube.outcomeNeedsReason" value = "unexplained" /><camunda : property name =
        "jube.dueBusiness" value = "PT8H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "assessRoute" name = "Explained?" default = "toAccepted"><bpmn : documentation>
        Decides whether the evidence explained the funds.If it did not, the case is referred to the reporting officer.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="chase" name="Chase the customer" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>The customer has not replied in five days. Contact them again,
        record it in a case note, then press Done.</ bpmn : documentation><bpmn : extensionElements><camunda :
        properties><camunda : property name = "jube.due" value = "P1D" /></ camunda : properties></ bpmn :
        extensionElements></ bpmn : userTask>
           <bpmn : endEvent id= "doneAccepted" name = "Source of funds accepted"><bpmn : documentation>The source of
        funds was explained to the satisfaction of the reviewer.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneReferred" name = "Not explained, referred to the reporting officer"><bpmn :
        documentation>The source of funds was not explained, so the case is referred to the reporting officer.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneChased" name="Chased"><bpmn:documentation>No evidence arrived in time and the customer was chased,
        so the process ends.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="similarError" sourceRef="similarFailed" targetRef="assess"/>
<bpmn:sequenceFlow id="toAsk" sourceRef="start" targetRef="ask"/>
<bpmn:sequenceFlow id="toWait" sourceRef="ask" targetRef="wait"/>
<bpmn:sequenceFlow id="toReplied" sourceRef="wait" targetRef="replied"/>
<bpmn:sequenceFlow id="toSilence" sourceRef="wait" targetRef="silence"/>
<bpmn:sequenceFlow id="toSimilar" sourceRef="replied" targetRef="similar"/>
<bpmn:sequenceFlow id="toAssess" sourceRef="similar" targetRef="assess"/>
<bpmn:sequenceFlow id="toAssessRoute" sourceRef="assess" targetRef="assessRoute"/>
<bpmn:sequenceFlow id="toAccepted" sourceRef="assessRoute" targetRef="doneAccepted" name="Source explained"/>
<bpmn:sequenceFlow id="toReferred" sourceRef="assessRoute" targetRef="doneReferred" name="Not explained"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_outcome and assess_outcome eq 'unexplained'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toChase" sourceRef="silence" targetRef="chase"/>
<bpmn:sequenceFlow id="toChased" sourceRef="chase" targetRef="doneChased"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="source-of-funds-request-diagram"><bpmndi:BPMNPlane id="source-of-funds-request-plane" bpmnElement="source-of-funds-request">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="ask-shape" bpmnElement="ask"><dc:Bounds x="255" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="wait-shape" bpmnElement="wait" isMarkerVisible="true"><dc:Bounds x="450" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="replied-shape" bpmnElement="replied"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="silence-shape" bpmnElement="silence"><dc:Bounds x="627" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similar-shape" bpmnElement="similar"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similarFailed-shape" bpmnElement="similarFailed"><dc:Bounds x="783" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assess-shape" bpmnElement="assess"><dc:Bounds x="935" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assessRoute-shape" bpmnElement="assessRoute" isMarkerVisible="true"><dc:Bounds x="1130" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="chase-shape" bpmnElement="chase"><dc:Bounds x="765" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneAccepted-shape" bpmnElement="doneAccepted"><dc:Bounds x="1307" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneReferred-shape" bpmnElement="doneReferred"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneChased-shape" bpmnElement="doneChased"><dc:Bounds x="967" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="similarError-edge" bpmnElement="similarError"><di:waypoint x="801" y="168"/><di:waypoint x="801" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAsk-edge" bpmnElement="toAsk"><di:waypoint x="153" y="110"/><di:waypoint x="255" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWait-edge" bpmnElement="toWait"><di:waypoint x="355" y="110"/><di:waypoint x="450" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReplied-edge" bpmnElement="toReplied"><di:waypoint x="500" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSilence-edge" bpmnElement="toSilence"><di:waypoint x="500" y="110"/><di:waypoint x="563" y="110"/><di:waypoint x="563" y="350"/><di:waypoint x="627" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSimilar-edge" bpmnElement="toSimilar"><di:waypoint x="663" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAssess-edge" bpmnElement="toAssess"><di:waypoint x="865" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAssessRoute-edge" bpmnElement="toAssessRoute"><di:waypoint x="1035" y="110"/><di:waypoint x="1130" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAccepted-edge" bpmnElement="toAccepted"><di:waypoint x="1180" y="110"/><di:waypoint x="1307" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReferred-edge" bpmnElement="toReferred"><di:waypoint x="1180" y="110"/><di:waypoint x="1243" y="110"/><di:waypoint x="1243" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChase-edge" bpmnElement="toChase"><di:waypoint x="663" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChased-edge" bpmnElement="toChased"><di:waypoint x="865" y="350"/><di:waypoint x="967" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '3248698943ec5b5f652d95349067d93a0f250b17271276062731e101c997f24c', 4, 90,
        '["jube.tool.CaseSimilarityGet"]', '[]', '[]', 'Administrator', 10, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('1d108c1a-17ee-934e-a249-dd8cf3aee280', 'enhanced-due-diligence', 1, 1, 'Enhanced due diligence',
        'Collects extra evidence about a high risk customer, assesses the risk and decides to keep, restrict or exit the relationship, with senior sign-off before an exit.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="enhanced-due-diligence-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="enhanced-due-diligence" name="Enhanced due diligence" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Collects extra evidence about a high risk customer and decides whether to keep, restrict or
        exit the relationship.
        Starts when : A person starts it by hand on a case about a high risk customer.
        Produces : A kept relationship, a restricted one, or an exit agreed by senior management.
        Owner : Analysts collect and assess, and a supervisor signs off any exit.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Enhanced due diligence triggered"><bpmn : documentation>A person
        starts it by hand on a case about a high risk customer.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "gather" name = "Read the case summary" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSummaryGet"><bpmn : documentation>Reads the summary of the case so the review starts from what
        Jube already knows.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda :
        inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "gatherFailed" attachedToRef= "gather"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="collect" name="Collect the extra evidence" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Gather source of wealth,
        beneficial ownership and the purpose of the relationship, and attach each document to the case with a note, then
        press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.dueBusiness" value = "PT24H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : userTask id= "assess" name = "Assess the customer risk" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>Read the evidence.Choose Keep the relationship if the
        risk is acceptable, Keep with restrictions if it needs controls, or Exit the relationship, and say why for the
        last two.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.outcomes" value = "keep:Keep the relationship|restrict:Keep with restrictions|exit:Exit the relationship"
        /><camunda : property name = "jube.outcomeNeedsReason" value = "restrict,exit" /><camunda : property name =
        "jube.dueBusiness" value = "PT8H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Outcome?" default = "toKept"><bpmn : documentation>Decides from
        the assessment.An exit needs senior sign - off, restrictions end as restricted, and anything else keeps the
        relationship.</ bpmn : documentation></ bpmn : exclusiveGateway>
           <bpmn : userTask id= "signoff" name = "Senior sign-off of the exit" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>The assessor wants to exit the relationship.Agree only
        if the evidence supports it, and say why.You must be a different person from the assessor.</ bpmn :
        documentation><bpmn : extensionElements><camunda : properties><camunda : property name = "jube.differentPerson"
        value = "true" /><camunda : property name = "jube.outcomes" value = "agreed:Agree to exit|declined:Do not exit"
        /><camunda : property name = "jube.outcomeNeedsReason" value = "agreed,declined" /><camunda : property name =
        "jube.dueBusiness" value = "PT4H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "signoffRoute" name = "Agreed?" default = "toExit"><bpmn : documentation>Decides
        whether senior management agreed to the exit.If not, the relationship is kept with restrictions.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneKept" name="Relationship kept"><bpmn:documentation>The review concluded that the relationship stays as it is.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRestricted" name="Kept with restrictions"><bpmn:documentation>The relationship continues, with
        restrictions on the account.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneExit" name = "Exit agreed"><bpmn : documentation>A supervisor agreed that the
        relationship should end.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneDeclined" name = "Exit declined, kept with restrictions"><bpmn : documentation>A
        supervisor did not agree to exit, so the relationship continues with restrictions.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="collect"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toCollect" sourceRef="gather" targetRef="collect"/>
<bpmn:sequenceFlow id="toAssess" sourceRef="collect" targetRef="assess"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="assess" targetRef="route"/>
<bpmn:sequenceFlow id="toSignoff" sourceRef="route" targetRef="signoff" name="Exit the relationship"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_outcome and assess_outcome eq 'exit'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toRestricted" sourceRef="route" targetRef="doneRestricted" name="Keep with restrictions"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_outcome and assess_outcome eq 'restrict'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toKept" sourceRef="route" targetRef="doneKept" name="Keep the relationship"/>
<bpmn:sequenceFlow id="toSignoffRoute" sourceRef="signoff" targetRef="signoffRoute"/>
<bpmn:sequenceFlow id="toDeclined" sourceRef="signoffRoute" targetRef="doneDeclined" name="Do not exit"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty signoff_outcome and signoff_outcome eq 'declined'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toExit" sourceRef="signoffRoute" targetRef="doneExit" name="Agree to exit"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="enhanced-due-diligence-diagram"><bpmndi:BPMNPlane id="enhanced-due-diligence-plane" bpmnElement="enhanced-due-diligence">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="collect-shape" bpmnElement="collect"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assess-shape" bpmnElement="assess"><dc:Bounds x="595" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="790" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="signoff-shape" bpmnElement="signoff"><dc:Bounds x="935" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="signoffRoute-shape" bpmnElement="signoffRoute" isMarkerVisible="true"><dc:Bounds x="1130" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneKept-shape" bpmnElement="doneKept"><dc:Bounds x="967" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRestricted-shape" bpmnElement="doneRestricted"><dc:Bounds x="967" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneExit-shape" bpmnElement="doneExit"><dc:Bounds x="1307" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneDeclined-shape" bpmnElement="doneDeclined"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCollect-edge" bpmnElement="toCollect"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAssess-edge" bpmnElement="toAssess"><di:waypoint x="525" y="230"/><di:waypoint x="595" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="695" y="230"/><di:waypoint x="790" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSignoff-edge" bpmnElement="toSignoff"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRestricted-edge" bpmnElement="toRestricted"><di:waypoint x="840" y="230"/><di:waypoint x="903" y="230"/><di:waypoint x="903" y="350"/><di:waypoint x="967" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toKept-edge" bpmnElement="toKept"><di:waypoint x="840" y="230"/><di:waypoint x="967" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSignoffRoute-edge" bpmnElement="toSignoffRoute"><di:waypoint x="1035" y="110"/><di:waypoint x="1130" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDeclined-edge" bpmnElement="toDeclined"><di:waypoint x="1180" y="110"/><di:waypoint x="1243" y="110"/><di:waypoint x="1243" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toExit-edge" bpmnElement="toExit"><di:waypoint x="1180" y="110"/><di:waypoint x="1307" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'a329a1d00fc27607cf064bbc3c8d1ef3fce448b5c2a1b35876032e8bece0c5c0', 4, 90,
        '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 11, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('c3ff3e21-dffe-f005-3345-a17d2f595118', 'adverse-media-and-pep-review', 1, 1,
        'Review adverse media and PEP findings',
        'A person reviews screening findings for adverse media or political exposure, assesses how serious they are and obtains senior approval where they are serious.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="adverse-media-and-pep-review-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="adverse-media-and-pep-review" name="Review adverse media and PEP findings" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure a person reviews screening findings for adverse media or political exposure and that serious ones get senior approval.
Starts when: A person starts it by hand on a case that carries screening findings.
Produces: Nothing adverse, a noted minor finding, or a senior decision to keep or decline the relationship.
        Owner : Analysts review and a supervisor approves any serious finding or political exposure.</ bpmn :
        documentation>
           <bpmn : startEvent id= "start" name = "Findings to review"><bpmn : documentation>A person starts it by hand
        on a case that carries screening findings.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "similar" name = "Look for similar cases" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSimilarityGet"><bpmn : documentation>Finds cases that look like this one so the reviewer can see
        how earlier findings were treated.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><
        camunda : inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "similarFailed" attachedToRef= "similar"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="screen" name="Review the media and PEP findings" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Read each finding and its source. Choose Nothing adverse if none applies,
        Adverse media found for negative coverage, or Politically exposed person, and say why for the last two.</ bpmn :
        documentation><bpmn : extensionElements><camunda : properties><camunda : property name = "jube.outcomes" value =
        "none:Nothing adverse|adverse:Adverse media found|pep:Politically exposed person" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "adverse,pep" /><camunda : property name = "jube.dueBusiness" value = "PT8H"
        /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Finding?" default = "toNothing"><bpmn : documentation>Decides
        from the reviewer & apos;
s
choice. Adverse media goes to a seriousness check, political exposure goes straight to senior approval, and anything else ends with nothing adverse.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="seriousness" name="Assess how serious the finding is" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Judge how recent, reliable and relevant the coverage is. Choose Minor, note it, or Serious, escalate, and say why for the second.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.outcomes" value="minor:Minor, note it|serious:Serious, escalate"/><camunda:property name="jube.outcomeNeedsReason" value="serious"/><camunda:property name="jube.dueBusiness" value="PT4H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="seriousRoute" name="Serious?" default="toNoted"><bpmn:documentation>Decides whether the finding is serious. A serious one goes to senior approval, anything else is noted.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="approval" name="Senior approval of the relationship" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Read the findings and decide whether the relationship may continue. You must be a different person from the reviewer.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.differentPerson" value="true"/><camunda:property name="jube.outcomes" value="continue:Continue the relationship|decline:Decline the relationship"/><camunda:property name="jube.outcomeNeedsReason" value="continue,decline"/><camunda:property name="jube.dueBusiness" value="PT4H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:endEvent id="doneNothing" name="Nothing adverse"><bpmn:documentation>The search found nothing adverse.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneNoted" name="Minor finding noted"><bpmn:documentation>A minor finding was recorded on the case and nothing more is needed.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneContinue" name="Relationship continues"><bpmn:documentation>A supervisor approved continuing the relationship.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneDecline" name="Relationship declined"><bpmn:documentation>A supervisor decided the relationship should be declined.</bpmn:documentation></bpmn:endEvent>
<bpmn:exclusiveGateway id="approvalRoute" name="Continue?" default="toContinue"><bpmn:documentation>Decides whether senior management allowed the relationship to continue.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:sequenceFlow id="similarError" sourceRef="similarFailed" targetRef="screen"/>
<bpmn:sequenceFlow id="toSimilar" sourceRef="start" targetRef="similar"/>
<bpmn:sequenceFlow id="toScreen" sourceRef="similar" targetRef="screen"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="screen" targetRef="route"/>
<bpmn:sequenceFlow id="toSeriousness" sourceRef="route" targetRef="seriousness" name="Adverse media found"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty screen_outcome and screen_outcome eq 'adverse'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApproval" sourceRef="route" targetRef="approval" name="Politically exposed person"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty screen_outcome and screen_outcome eq 'pep'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toNothing" sourceRef="route" targetRef="doneNothing" name="Nothing adverse"/>
<bpmn:sequenceFlow id="toSeriousRoute" sourceRef="seriousness" targetRef="seriousRoute"/>
<bpmn:sequenceFlow id="toApprovalSerious" sourceRef="seriousRoute" targetRef="approval" name="Serious"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty seriousness_outcome and seriousness_outcome eq 'serious'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toNoted" sourceRef="seriousRoute" targetRef="doneNoted" name="Minor"/>
<bpmn:sequenceFlow id="toApprovalRoute" sourceRef="approval" targetRef="approvalRoute"/>
<bpmn:sequenceFlow id="toDecline" sourceRef="approvalRoute" targetRef="doneDecline" name="Decline the relationship"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty approval_outcome and approval_outcome eq 'decline'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toContinue" sourceRef="approvalRoute" targetRef="doneContinue" name="Continue the relationship"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="adverse-media-and-pep-review-diagram"><bpmndi:BPMNPlane id="adverse-media-and-pep-review-plane" bpmnElement="adverse-media-and-pep-review">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similar-shape" bpmnElement="similar"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similarFailed-shape" bpmnElement="similarFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="screen-shape" bpmnElement="screen"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="seriousness-shape" bpmnElement="seriousness"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="seriousRoute-shape" bpmnElement="seriousRoute" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approval-shape" bpmnElement="approval"><dc:Bounds x="1105" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneNothing-shape" bpmnElement="doneNothing"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneNoted-shape" bpmnElement="doneNoted"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneContinue-shape" bpmnElement="doneContinue"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneDecline-shape" bpmnElement="doneDecline"><dc:Bounds x="1307" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approvalRoute-shape" bpmnElement="approvalRoute" isMarkerVisible="true"><dc:Bounds x="1300" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="similarError-edge" bpmnElement="similarError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSimilar-edge" bpmnElement="toSimilar"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toScreen-edge" bpmnElement="toScreen"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSeriousness-edge" bpmnElement="toSeriousness"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApproval-edge" bpmnElement="toApproval"><di:waypoint x="670" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toNothing-edge" bpmnElement="toNothing"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSeriousRoute-edge" bpmnElement="toSeriousRoute"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprovalSerious-edge" bpmnElement="toApprovalSerious"><di:waypoint x="1010" y="110"/><di:waypoint x="1057" y="110"/><di:waypoint x="1057" y="230"/><di:waypoint x="1105" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toNoted-edge" bpmnElement="toNoted"><di:waypoint x="1010" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprovalRoute-edge" bpmnElement="toApprovalRoute"><di:waypoint x="1205" y="230"/><di:waypoint x="1252" y="230"/><di:waypoint x="1252" y="110"/><di:waypoint x="1300" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDecline-edge" bpmnElement="toDecline"><di:waypoint x="1350" y="110"/><di:waypoint x="1328" y="110"/><di:waypoint x="1328" y="350"/><di:waypoint x="1307" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toContinue-edge" bpmnElement="toContinue"><di:waypoint x="1350" y="110"/><di:waypoint x="1328" y="110"/><di:waypoint x="1328" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '895225458b64d45834d75018ea867b12cb89ccdd2273c938e44c93514c0ba02b', 4, 90, '["jube.tool.CaseSimilarityGet"]', '[]', '[]', 'Administrator', 12, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('6ee8e27d-5c44-9986-961b-18f2c077d218', 'periodic-kyc-refresh', 1, 1, 'Refresh customer details periodically',
        'Asks for refreshed documents when a review date is reached, waits or chases after fourteen days, then a person updates the profile and, if the risk changed, a supervisor chooses a rating that is proposed to the entity risk register.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="periodic-kyc-refresh-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:message id="informationReceived" name="information-received"/><bpmn:process id="periodic-kyc-refresh" name="Refresh customer details periodically" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Asks a customer for refreshed documents when a review date is reached and keeps the profile and risk rating current.
Starts when: A person starts it by hand on a case when a review date is reached. A case note wakes it through the Information received hook.
Produces: A confirmed unchanged profile, an updated profile, or a proposed change of rating.
        Owner : Analysts request and update, and a supervisor re - rates the risk.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Review date reached"><bpmn : documentation>A person starts it by hand
        on a case when a review date is reached.A case note wakes it through the Information received hook.</ bpmn :
        documentation></ bpmn : startEvent>
           <bpmn : userTask id= "request" name = "Request refreshed documents" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Ask the customer for current
        identification,
        proof of address and confirmation of the nature of their business. Record the request and date in a case note, then
        press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.due" value = "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : eventBasedGateway id= "wait" name = "Documents?"><bpmn : documentation>Waits for whichever happens
        first : a case note records the documents arriving, or fourteen days pass in silence.</ bpmn : documentation></
        bpmn : eventBasedGateway>
           <bpmn : intermediateCatchEvent id= "received" name = "Documents received"><bpmn : documentation>The process
        carries on as soon as the customer sends the documents.</ bpmn : documentation><bpmn : messageEventDefinition
        messageRef= "informationReceived" /></ bpmn : intermediateCatchEvent>
           <bpmn : intermediateCatchEvent id= "silence" name = "14 days"><bpmn : documentation>Waits fourteen days for
        the documents.If none have arrived by then the customer is chased.</ bpmn : documentation><bpmn :
        timerEventDefinition><bpmn : timeDuration>P14D</ bpmn : timeDuration></ bpmn : timerEventDefinition></ bpmn :
        intermediateCatchEvent>
           <bpmn : userTask id= "update" name = "Update the customer profile" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Compare the documents with the profile.
        Choose Nothing has changed, Details changed once you have updated the profile, or Risk rating changed if the
        change affects the risk, and say why for the last.</ bpmn : documentation><bpmn : extensionElements><camunda :
        properties><camunda : property name = "jube.outcomes" value =
        "unchanged:Nothing has changed|changed:Details changed|risk:Risk rating changed" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "risk" /><camunda : property name = "jube.due" value = "P2D" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Risk changed?" default = "toUnchanged"><bpmn : documentation>
        Decides from the update.A change to the risk rating goes to a supervisor, a changed profile ends as updated, and
        anything else ends as unchanged.</ bpmn : documentation></ bpmn : exclusiveGateway>
           <bpmn : userTask id= "rerate" name = "Re-rate the customer" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>Read the changes and choose the rating that policy
        gives, with the reason.The choice is proposed to the entity risk register, where a second person approves it
        before it takes effect.Choose No change to keep the present rating.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.outcomes" value =
        "low:Low|medium:Medium|high:High|keep:No change" /><camunda : property name = "jube.outcomeNeedsReason" value =
        "low,medium,high" /><camunda : property name = "jube.dueBusiness" value = "PT8H" /></ camunda : properties></
        bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "tierRoute" name = "Which rating?" default = "toKept"><bpmn : documentation>
        Sends the supervisor & apos;
s
choice to the matching proposal. No change ends the process.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="proposeLow" name="Propose Low" camunda:type="external" camunda:topic="jube.tool.EntityRiskRatingProposeForCase"><bpmn:documentation>Proposes Low for the key of the case, in the name of the person the process runs as. It waits for a second person.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/><camunda:inputParameter name="tierId">1</camunda:inputParameter><camunda:inputParameter name="reason" jube:variable="rerate_reason"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="proposeLowFailed" attachedToRef="proposeLow"><bpmn:documentation>The proposal was refused, so a person takes it on.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="proposeMedium" name="Propose Medium" camunda:type="external" camunda:topic="jube.tool.EntityRiskRatingProposeForCase"><bpmn:documentation>Proposes Medium for the key of the case, in the name of the person the process runs as. It waits for a second person.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/><camunda:inputParameter name="tierId">2</camunda:inputParameter><camunda:inputParameter name="reason" jube:variable="rerate_reason"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="proposeMediumFailed" attachedToRef="proposeMedium"><bpmn:documentation>The proposal was refused, so a person takes it on.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="proposeHigh" name="Propose High" camunda:type="external" camunda:topic="jube.tool.EntityRiskRatingProposeForCase"><bpmn:documentation>Proposes High for the key of the case, in the name of the person the process runs as. It waits for a second person.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/><camunda:inputParameter name="tierId">3</camunda:inputParameter><camunda:inputParameter name="reason" jube:variable="rerate_reason"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="proposeHighFailed" attachedToRef="proposeHigh"><bpmn:documentation>The proposal was refused, so a person takes it on.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="proposalFailed" name="Propose the rating by hand" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>The rating proposal was refused, for example because one is already waiting for this key. Check the entity risk register, propose the rating there if it is still needed, then press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="PT8H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:endEvent id="doneKept" name="Rating kept"><bpmn:documentation>The supervisor kept the present rating.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneByHand" name="Handled by hand"><bpmn:documentation>The proposal was refused and was dealt with by hand.</bpmn:documentation></bpmn:endEvent>
<bpmn:userTask id="chase" name="Chase the customer for the documents" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>The documents are overdue. Contact the customer again and record it in a case note, then press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P1D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:endEvent id="doneUnchanged" name="Profile confirmed unchanged"><bpmn:documentation>The reviewer confirmed that nothing about the customer has changed.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneChanged" name="Profile updated"><bpmn:documentation>The customer details were updated.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRerated" name="Rating proposed"><bpmn:documentation>The chosen rating was proposed and waits for a second person.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneChased" name="Chased"><bpmn:documentation>No documents arrived in time and the customer was chased, so the process ends.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="proposeLowError" sourceRef="proposeLowFailed" targetRef="proposalFailed"/>
<bpmn:sequenceFlow id="proposeMediumError" sourceRef="proposeMediumFailed" targetRef="proposalFailed"/>
<bpmn:sequenceFlow id="proposeHighError" sourceRef="proposeHighFailed" targetRef="proposalFailed"/>
<bpmn:sequenceFlow id="toRequest" sourceRef="start" targetRef="request"/>
<bpmn:sequenceFlow id="toWait" sourceRef="request" targetRef="wait"/>
<bpmn:sequenceFlow id="toReceived" sourceRef="wait" targetRef="received"/>
<bpmn:sequenceFlow id="toSilence" sourceRef="wait" targetRef="silence"/>
<bpmn:sequenceFlow id="toUpdate" sourceRef="received" targetRef="update"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="update" targetRef="route"/>
<bpmn:sequenceFlow id="toRerate" sourceRef="route" targetRef="rerate" name="Risk rating changed"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty update_outcome and update_outcome eq 'risk'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toChanged" sourceRef="route" targetRef="doneChanged" name="Details changed"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty update_outcome and update_outcome eq 'changed'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toUnchanged" sourceRef="route" targetRef="doneUnchanged" name="Nothing has changed"/>
<bpmn:sequenceFlow id="toTierRoute" sourceRef="rerate" targetRef="tierRoute"/>
<bpmn:sequenceFlow id="toLow" sourceRef="tierRoute" targetRef="proposeLow" name="Low"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty rerate_outcome and rerate_outcome eq 'low'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toMedium" sourceRef="tierRoute" targetRef="proposeMedium" name="Medium"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty rerate_outcome and rerate_outcome eq 'medium'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toHigh" sourceRef="tierRoute" targetRef="proposeHigh" name="High"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty rerate_outcome and rerate_outcome eq 'high'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toKept" sourceRef="tierRoute" targetRef="doneKept" name="No change"/>
<bpmn:sequenceFlow id="toLowDone" sourceRef="proposeLow" targetRef="doneRerated"/>
<bpmn:sequenceFlow id="toMediumDone" sourceRef="proposeMedium" targetRef="doneRerated"/>
<bpmn:sequenceFlow id="toHighDone" sourceRef="proposeHigh" targetRef="doneRerated"/>
<bpmn:sequenceFlow id="toByHandDone" sourceRef="proposalFailed" targetRef="doneByHand"/>
<bpmn:sequenceFlow id="toChase" sourceRef="silence" targetRef="chase"/>
<bpmn:sequenceFlow id="toChased" sourceRef="chase" targetRef="doneChased"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="periodic-kyc-refresh-diagram"><bpmndi:BPMNPlane id="periodic-kyc-refresh-plane" bpmnElement="periodic-kyc-refresh">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="request-shape" bpmnElement="request"><dc:Bounds x="255" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="wait-shape" bpmnElement="wait" isMarkerVisible="true"><dc:Bounds x="450" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="received-shape" bpmnElement="received"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="silence-shape" bpmnElement="silence"><dc:Bounds x="627" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="update-shape" bpmnElement="update"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rerate-shape" bpmnElement="rerate"><dc:Bounds x="1105" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="tierRoute-shape" bpmnElement="tierRoute" isMarkerVisible="true"><dc:Bounds x="1300" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeLow-shape" bpmnElement="proposeLow"><dc:Bounds x="1445" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeLowFailed-shape" bpmnElement="proposeLowFailed"><dc:Bounds x="1463" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeMedium-shape" bpmnElement="proposeMedium"><dc:Bounds x="1445" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeMediumFailed-shape" bpmnElement="proposeMediumFailed"><dc:Bounds x="1463" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeHigh-shape" bpmnElement="proposeHigh"><dc:Bounds x="1445" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposeHighFailed-shape" bpmnElement="proposeHighFailed"><dc:Bounds x="1463" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="proposalFailed-shape" bpmnElement="proposalFailed"><dc:Bounds x="1615" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneKept-shape" bpmnElement="doneKept"><dc:Bounds x="1477" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneByHand-shape" bpmnElement="doneByHand"><dc:Bounds x="1817" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="chase-shape" bpmnElement="chase"><dc:Bounds x="765" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneUnchanged-shape" bpmnElement="doneUnchanged"><dc:Bounds x="1137" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneChanged-shape" bpmnElement="doneChanged"><dc:Bounds x="1137" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRerated-shape" bpmnElement="doneRerated"><dc:Bounds x="1647" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneChased-shape" bpmnElement="doneChased"><dc:Bounds x="967" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="proposeLowError-edge" bpmnElement="proposeLowError"><di:waypoint x="1481" y="168"/><di:waypoint x="1481" y="230"/><di:waypoint x="1615" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="proposeMediumError-edge" bpmnElement="proposeMediumError"><di:waypoint x="1481" y="288"/><di:waypoint x="1481" y="230"/><di:waypoint x="1615" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="proposeHighError-edge" bpmnElement="proposeHighError"><di:waypoint x="1481" y="408"/><di:waypoint x="1481" y="230"/><di:waypoint x="1615" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRequest-edge" bpmnElement="toRequest"><di:waypoint x="153" y="110"/><di:waypoint x="255" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWait-edge" bpmnElement="toWait"><di:waypoint x="355" y="110"/><di:waypoint x="450" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReceived-edge" bpmnElement="toReceived"><di:waypoint x="500" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSilence-edge" bpmnElement="toSilence"><di:waypoint x="500" y="110"/><di:waypoint x="563" y="110"/><di:waypoint x="563" y="350"/><di:waypoint x="627" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toUpdate-edge" bpmnElement="toUpdate"><di:waypoint x="663" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRerate-edge" bpmnElement="toRerate"><di:waypoint x="1010" y="110"/><di:waypoint x="1105" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChanged-edge" bpmnElement="toChanged"><di:waypoint x="1010" y="110"/><di:waypoint x="1073" y="110"/><di:waypoint x="1073" y="350"/><di:waypoint x="1137" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toUnchanged-edge" bpmnElement="toUnchanged"><di:waypoint x="1010" y="110"/><di:waypoint x="1073" y="110"/><di:waypoint x="1073" y="230"/><di:waypoint x="1137" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTierRoute-edge" bpmnElement="toTierRoute"><di:waypoint x="1205" y="110"/><di:waypoint x="1300" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toLow-edge" bpmnElement="toLow"><di:waypoint x="1350" y="110"/><di:waypoint x="1445" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toMedium-edge" bpmnElement="toMedium"><di:waypoint x="1350" y="110"/><di:waypoint x="1397" y="110"/><di:waypoint x="1397" y="230"/><di:waypoint x="1445" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toHigh-edge" bpmnElement="toHigh"><di:waypoint x="1350" y="110"/><di:waypoint x="1397" y="110"/><di:waypoint x="1397" y="350"/><di:waypoint x="1445" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toKept-edge" bpmnElement="toKept"><di:waypoint x="1350" y="110"/><di:waypoint x="1413" y="110"/><di:waypoint x="1413" y="470"/><di:waypoint x="1477" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toLowDone-edge" bpmnElement="toLowDone"><di:waypoint x="1545" y="110"/><di:waypoint x="1647" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toMediumDone-edge" bpmnElement="toMediumDone"><di:waypoint x="1545" y="230"/><di:waypoint x="1596" y="230"/><di:waypoint x="1596" y="110"/><di:waypoint x="1647" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toHighDone-edge" bpmnElement="toHighDone"><di:waypoint x="1545" y="350"/><di:waypoint x="1596" y="350"/><di:waypoint x="1596" y="110"/><di:waypoint x="1647" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toByHandDone-edge" bpmnElement="toByHandDone"><di:waypoint x="1715" y="230"/><di:waypoint x="1817" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChase-edge" bpmnElement="toChase"><di:waypoint x="663" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toChased-edge" bpmnElement="toChased"><di:waypoint x="865" y="350"/><di:waypoint x="967" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'a6420dfdda03f47156ce98f9ff44c90d308accde6fe6d85802969b0605767933', 4, 90, '["jube.tool.EntityRiskRatingProposeForCase"]', '[]', '[]', 'Administrator', 13, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('08a3dc87-afab-9abe-6444-f36f611177b1', 'suspicious-activity-report-filing', 1, 1,
        'File a suspicious activity report',
        'A person drafts a report, a second person approves it for filing, sends it back or decides not to file, and the filing is recorded within a day.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="suspicious-activity-report-filing-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="suspicious-activity-report-filing" name="File a suspicious activity report" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Takes a confirmed suspicion through drafting, approval and filing, and escalates a filing
        that is at risk of missing its deadline.
        Starts when : A person starts it by hand on a case where suspicion has been confirmed.
        Produces : A filed report with its reference recorded, a decision not to file, or an escalation because the
        filing is late.
        Owner : Analysts draft, and a supervisor acting as reporting officer approves and files.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Suspicion confirmed"><bpmn : documentation>A person starts it by hand
        on a case where suspicion has been confirmed.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "draft" name = "Draft the report" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Write the narrative,
        name the parties and list the transactions on the case, attach the draft with a case note, then press Done.</
        bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.dueBusiness" value = "PT8H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : userTask id= "approve" name = "Approve the report for filing" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>Read the draft.Choose Approve for filing,
        Send back for rework or Decide not to file, and say why for the last two.You must be a different person from the
        author.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.differentPerson" value = "true" /><camunda : property name = "jube.outcomes" value =
        "file:Approve for filing|rework:Send back for rework|nofile:Decide not to file" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "rework,nofile" /><camunda : property name = "jube.dueBusiness" value = "PT4H"
        /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Decision?" default = "toFile"><bpmn : documentation>Decides from
        the approver & apos;
s
choice. Rework returns to the draft, a decision not to file ends the process, and anything else goes to filing.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="file" name="File the report with the authority" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Submit the approved report to the financial intelligence unit, then record the reference number in a case note and press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.dueBusiness" value="PT24H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:boundaryEvent id="fileLate" name="P2D" attachedToRef="file"><bpmn:documentation>Waits two days for the filing to be recorded. If it has not been by then the filing is escalated.</bpmn:documentation><bpmn:timerEventDefinition><bpmn:timeDuration>P2D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>
<bpmn:endEvent id="doneFiled" name="Report filed"><bpmn:documentation>The report was filed with the authority.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneNoFile" name="Decided not to file"><bpmn:documentation>The decision was not to file, and the reason stays on the case.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneLate" name="Escalated, filing at risk"><bpmn:documentation>Filing was late, so it was escalated.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="toDraft" sourceRef="start" targetRef="draft"/>
<bpmn:sequenceFlow id="toApprove" sourceRef="draft" targetRef="approve"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="approve" targetRef="route"/>
<bpmn:sequenceFlow id="toRework" sourceRef="route" targetRef="draft" name="Send back for rework"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty approve_outcome and approve_outcome eq 'rework'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toNoFile" sourceRef="route" targetRef="doneNoFile" name="Decide not to file"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty approve_outcome and approve_outcome eq 'nofile'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toFile" sourceRef="route" targetRef="file" name="Approve for filing"/>
<bpmn:sequenceFlow id="toFiled" sourceRef="file" targetRef="doneFiled"/>
<bpmn:sequenceFlow id="toLate" sourceRef="fileLate" targetRef="doneLate"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="suspicious-activity-report-filing-diagram"><bpmndi:BPMNPlane id="suspicious-activity-report-filing-plane" bpmnElement="suspicious-activity-report-filing">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="draft-shape" bpmnElement="draft"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approve-shape" bpmnElement="approve"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="file-shape" bpmnElement="file"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="fileLate-shape" bpmnElement="fileLate"><dc:Bounds x="783" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFiled-shape" bpmnElement="doneFiled"><dc:Bounds x="967" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneNoFile-shape" bpmnElement="doneNoFile"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneLate-shape" bpmnElement="doneLate"><dc:Bounds x="967" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toDraft-edge" bpmnElement="toDraft"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprove-edge" bpmnElement="toApprove"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRework-edge" bpmnElement="toRework"><di:waypoint x="670" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toNoFile-edge" bpmnElement="toNoFile"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFile-edge" bpmnElement="toFile"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFiled-edge" bpmnElement="toFiled"><di:waypoint x="865" y="110"/><di:waypoint x="967" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toLate-edge" bpmnElement="toLate"><di:waypoint x="801" y="168"/><di:waypoint x="801" y="230"/><di:waypoint x="967" y="230"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'f98ad312edf57d8db7c5e7b948050d7d3b02ff3ee28e9a4d41b8c47875353b25', 4, 90, '[]', '[]', '[]', 'Administrator', 14, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('17445c8d-7d01-2d8b-baf6-21f5d4b8a11d', 'card-fraud-customer-confirmation', 1, 1,
        'Confirm card fraud with the customer',
        'A person contacts the cardholder about a flagged card transaction. A denial blocks the card, no answer is retried after two hours and a confirmation clears the case.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="card-fraud-customer-confirmation-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="card-fraud-customer-confirmation" name="Confirm card fraud with the customer" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Gets a flagged card transaction confirmed or denied by the cardholder quickly and blocks the card on a denial.
Starts when: A person starts it by hand on a case about a flagged card transaction.
Produces: A transaction cleared by the cardholder, a blocked card, or an escalation when the cardholder cannot be
        reached.
        Owner : Analysts contact the cardholder within an hour.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Card transaction flagged"><bpmn : documentation>A person starts it by
        hand on a case about a flagged card transaction.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "gather" name = "Read the transaction details" camunda : type = "external" camunda :
        topic= "jube.tool.CaseSummaryGet"><bpmn : documentation>Reads the summary of the case so the caller can quote
        the amount,
        merchant and time to the cardholder.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name ="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
            <bpmn:boundaryEvent id="gatherFailed" attachedToRef="gather"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="contact" name="Contact the cardholder" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Call the cardholder on the number held on file and quote the transaction. Choose Cardholder confirms it was them,
        Cardholder denies it, or No answer.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><
        camunda : property name = "jube.outcomes" value =
        "genuine:Cardholder confirms it was them|fraud:Cardholder denies it|noanswer:No answer" /><camunda : property
        name = "jube.due" value = "PT1H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Answer?" default = "toCleared"><bpmn : documentation>Decides
        from the call.A denial blocks the card, no answer waits and tries again, and anything else clears the case.</
        bpmn : documentation></ bpmn : exclusiveGateway>
           <bpmn : userTask id= "block" name = "Block the card and raise a dispute" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>The cardholder denies the transaction.
        Block the card in the card system, raise a dispute and record both in a case note, then press Done.</ bpmn :
        documentation><bpmn : extensionElements><camunda : properties><camunda : property name = "jube.due" value =
        "PT1H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : intermediateCatchEvent id= "wait" name = "2 hours"><bpmn : documentation>Waits two hours before the
        cardholder is tried again.</ bpmn : documentation><bpmn : timerEventDefinition><bpmn : timeDuration>PT2H</ bpmn
        : timeDuration></ bpmn : timerEventDefinition></ bpmn : intermediateCatchEvent>
           <bpmn : userTask id= "retry" name = "Try the cardholder again" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Try the cardholder again, by text
        message or a second number if you can.Choose Cardholder confirms it was them, Cardholder denies it, or Escalate
        to a supervisor.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property
        name = "jube.outcomes" value =
        "genuine:Cardholder confirms it was them|fraud:Cardholder denies it|escalate:Escalate to a supervisor" /><
        camunda : property name = "jube.due" value = "PT1H" /></ camunda : properties></ bpmn : extensionElements></
        bpmn : userTask>
           <bpmn : exclusiveGateway id= "retryRoute" name = "Answer?" default = "toClearedAfterRetry"><bpmn :
        documentation>Decides from the second call.A denial blocks the card, escalation ends with a supervisor, and
        anything else clears the case.</ bpmn : documentation></ bpmn : exclusiveGateway>
           <bpmn : endEvent id= "doneBlocked" name = "Card blocked"><bpmn : documentation>The card was blocked and a
        dispute was raised.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneCleared" name = "Cleared by the cardholder"><bpmn : documentation>The cardholder
        confirmed the payments were theirs.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneClearedLater" name = "Cleared by the cardholder on the second try"><bpmn :
        documentation>The cardholder confirmed the payments on the second try.</ bpmn : documentation></ bpmn :
        endEvent>
           <bpmn : endEvent id= "doneEscalated" name = "Cardholder unreachable, escalated"><bpmn : documentation>The
        cardholder could not be reached, so a supervisor takes over.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="contact"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toContact" sourceRef="gather" targetRef="contact"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="contact" targetRef="route"/>
<bpmn:sequenceFlow id="toBlock" sourceRef="route" targetRef="block" name="Cardholder denies it"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty contact_outcome and contact_outcome eq 'fraud'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toWait" sourceRef="route" targetRef="wait" name="No answer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty contact_outcome and contact_outcome eq 'noanswer'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toCleared" sourceRef="route" targetRef="doneCleared" name="Cardholder confirms it was them"/>
<bpmn:sequenceFlow id="toBlocked" sourceRef="block" targetRef="doneBlocked"/>
<bpmn:sequenceFlow id="toRetry" sourceRef="wait" targetRef="retry"/>
<bpmn:sequenceFlow id="toRetryRoute" sourceRef="retry" targetRef="retryRoute"/>
<bpmn:sequenceFlow id="retryToBlock" sourceRef="retryRoute" targetRef="block" name="Cardholder denies it"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty retry_outcome and retry_outcome eq 'fraud'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toEscalated" sourceRef="retryRoute" targetRef="doneEscalated" name="Escalate to a supervisor"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty retry_outcome and retry_outcome eq 'escalate'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toClearedAfterRetry" sourceRef="retryRoute" targetRef="doneClearedLater" name="Cardholder confirms it was them"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="card-fraud-customer-confirmation-diagram"><bpmndi:BPMNPlane id="card-fraud-customer-confirmation-plane" bpmnElement="card-fraud-customer-confirmation">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="contact-shape" bpmnElement="contact"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="block-shape" bpmnElement="block"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="wait-shape" bpmnElement="wait"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="retry-shape" bpmnElement="retry"><dc:Bounds x="935" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="retryRoute-shape" bpmnElement="retryRoute" isMarkerVisible="true"><dc:Bounds x="1130" y="325" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneBlocked-shape" bpmnElement="doneBlocked"><dc:Bounds x="967" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneCleared-shape" bpmnElement="doneCleared"><dc:Bounds x="797" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneClearedLater-shape" bpmnElement="doneClearedLater"><dc:Bounds x="1307" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneEscalated-shape" bpmnElement="doneEscalated"><dc:Bounds x="1307" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toContact-edge" bpmnElement="toContact"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toBlock-edge" bpmnElement="toBlock"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWait-edge" bpmnElement="toWait"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCleared-edge" bpmnElement="toCleared"><di:waypoint x="670" y="230"/><di:waypoint x="797" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toBlocked-edge" bpmnElement="toBlocked"><di:waypoint x="865" y="110"/><di:waypoint x="967" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRetry-edge" bpmnElement="toRetry"><di:waypoint x="833" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRetryRoute-edge" bpmnElement="toRetryRoute"><di:waypoint x="1035" y="350"/><di:waypoint x="1130" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="retryToBlock-edge" bpmnElement="retryToBlock"><di:waypoint x="1180" y="350"/><di:waypoint x="972" y="350"/><di:waypoint x="972" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEscalated-edge" bpmnElement="toEscalated"><di:waypoint x="1180" y="350"/><di:waypoint x="1243" y="350"/><di:waypoint x="1243" y="470"/><di:waypoint x="1307" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toClearedAfterRetry-edge" bpmnElement="toClearedAfterRetry"><di:waypoint x="1180" y="350"/><di:waypoint x="1307" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '791dd430fc460ef4075775a8cc25786f29700e9b8173d6dbae379a96b9b86a86', 4, 90,
        '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 15, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('eba06ff9-f2e6-a88b-32e1-b174572caa26', 'chargeback-handling', 1, 1, 'Handle a chargeback',
        'A person decides whether to accept or dispute a chargeback, assembles evidence, waits for the merchant''s response and decides on the outcome.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="chargeback-handling-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:message id="informationReceived" name="information-received"/><bpmn:process id="chargeback-handling" name="Handle a chargeback" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Takes a chargeback from receipt to a decision, with the evidence assembled in time and the
        merchant & apos;
s
response waited for.
Starts when: A person starts it by hand on a case about a chargeback. A case note wakes it through the Information received hook.
Produces: An accepted chargeback, a won dispute, or a lost dispute.
Owner: Analysts assess and assemble evidence, and a supervisor decides the outcome.</bpmn:documentation>
<bpmn:startEvent id="start" name="Chargeback received"><bpmn:documentation>A person starts it by hand on a case about a chargeback. A case note wakes it through the Information received hook.</bpmn:documentation></bpmn:startEvent>
<bpmn:serviceTask id="gather" name="Read the case summary" camunda:type="external" camunda:topic="jube.tool.CaseSummaryGet"><bpmn:documentation>Reads the summary of the case so the assessor starts from the original transaction.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="gatherFailed" attachedToRef="gather"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="assess" name="Assess the chargeback" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Compare the chargeback reason with the original transaction and any delivery or authorisation evidence. Choose Dispute it if there is a defence, or Accept the chargeback, and say why for a dispute.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.outcomes" value="dispute:Dispute it|accept:Accept the chargeback"/><camunda:property name="jube.outcomeNeedsReason" value="dispute"/><camunda:property name="jube.dueBusiness" value="PT8H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="route" name="Dispute?" default="toAccepted"><bpmn:documentation>Decides from the assessment. A dispute goes to evidence gathering, anything else accepts the chargeback.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="evidence" name="Assemble the evidence" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Gather proof of authorisation, delivery and customer contact, attach each to the case with a note, submit the dispute to the card scheme and press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.dueBusiness" value="PT24H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:eventBasedGateway id="wait" name="Response?"><bpmn:documentation>Waits for whichever happens first: a case note records the scheme&apos;s
response, or fourteen days pass.</bpmn:documentation></bpmn:eventBasedGateway>
<bpmn:intermediateCatchEvent id="response" name="Response received"><bpmn:documentation>The process carries on as soon as the response arrives.</bpmn:documentation><bpmn:messageEventDefinition messageRef="informationReceived"/></bpmn:intermediateCatchEvent>
<bpmn:intermediateCatchEvent id="silence" name="14 days"><bpmn:documentation>Waits fourteen days for the scheme to respond. If it has not by then the case is treated as lost.</bpmn:documentation><bpmn:timerEventDefinition><bpmn:timeDuration>P14D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>
<bpmn:userTask id="decide" name="Decide the outcome" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Read the scheme&apos;s
response on the case. Choose Dispute won or Dispute lost, and say why.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.outcomes" value="won:Dispute won|lost:Dispute lost"/><camunda:property name="jube.outcomeNeedsReason" value="won,lost"/><camunda:property name="jube.dueBusiness" value="PT8H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="decideRoute" name="Won?" default="toWon"><bpmn:documentation>Decides from the outcome recorded. A lost dispute ends as lost, anything else ends as won.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneAccepted" name="Chargeback accepted"><bpmn:documentation>The chargeback was accepted without a dispute.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneWon" name="Dispute won"><bpmn:documentation>The dispute was won.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneLost" name="Dispute lost"><bpmn:documentation>The dispute was lost.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneSilent" name="No response, treated as lost"><bpmn:documentation>No response came in fourteen days, so the dispute is treated as lost.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="assess"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toAssess" sourceRef="gather" targetRef="assess"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="assess" targetRef="route"/>
<bpmn:sequenceFlow id="toEvidence" sourceRef="route" targetRef="evidence" name="Dispute it"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty assess_outcome and assess_outcome eq 'dispute'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toAccepted" sourceRef="route" targetRef="doneAccepted" name="Accept the chargeback"/>
<bpmn:sequenceFlow id="toWait" sourceRef="evidence" targetRef="wait"/>
<bpmn:sequenceFlow id="toResponse" sourceRef="wait" targetRef="response"/>
<bpmn:sequenceFlow id="toSilence" sourceRef="wait" targetRef="silence"/>
<bpmn:sequenceFlow id="toDecide" sourceRef="response" targetRef="decide"/>
<bpmn:sequenceFlow id="toSilent" sourceRef="silence" targetRef="doneSilent"/>
<bpmn:sequenceFlow id="toDecideRoute" sourceRef="decide" targetRef="decideRoute"/>
<bpmn:sequenceFlow id="toLost" sourceRef="decideRoute" targetRef="doneLost" name="Dispute lost"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty decide_outcome and decide_outcome eq 'lost'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toWon" sourceRef="decideRoute" targetRef="doneWon" name="Dispute won"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="chargeback-handling-diagram"><bpmndi:BPMNPlane id="chargeback-handling-plane" bpmnElement="chargeback-handling">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="assess-shape" bpmnElement="assess"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="evidence-shape" bpmnElement="evidence"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="wait-shape" bpmnElement="wait" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="response-shape" bpmnElement="response"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="silence-shape" bpmnElement="silence"><dc:Bounds x="1137" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="decide-shape" bpmnElement="decide"><dc:Bounds x="1275" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="decideRoute-shape" bpmnElement="decideRoute" isMarkerVisible="true"><dc:Bounds x="1470" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneAccepted-shape" bpmnElement="doneAccepted"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneWon-shape" bpmnElement="doneWon"><dc:Bounds x="1647" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneLost-shape" bpmnElement="doneLost"><dc:Bounds x="1647" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneSilent-shape" bpmnElement="doneSilent"><dc:Bounds x="1307" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAssess-edge" bpmnElement="toAssess"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEvidence-edge" bpmnElement="toEvidence"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAccepted-edge" bpmnElement="toAccepted"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWait-edge" bpmnElement="toWait"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toResponse-edge" bpmnElement="toResponse"><di:waypoint x="1010" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSilence-edge" bpmnElement="toSilence"><di:waypoint x="1010" y="110"/><di:waypoint x="1073" y="110"/><di:waypoint x="1073" y="230"/><di:waypoint x="1137" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDecide-edge" bpmnElement="toDecide"><di:waypoint x="1173" y="110"/><di:waypoint x="1275" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSilent-edge" bpmnElement="toSilent"><di:waypoint x="1173" y="230"/><di:waypoint x="1307" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDecideRoute-edge" bpmnElement="toDecideRoute"><di:waypoint x="1375" y="110"/><di:waypoint x="1470" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toLost-edge" bpmnElement="toLost"><di:waypoint x="1520" y="110"/><di:waypoint x="1583" y="110"/><di:waypoint x="1583" y="230"/><di:waypoint x="1647" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toWon-edge" bpmnElement="toWon"><di:waypoint x="1520" y="110"/><di:waypoint x="1647" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'f1cf523ca5f21bf07980005432a6566af22869b982cf71b713b49796f49f4092', 4, 90, '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 16, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('60a56b98-8eb0-6621-2bcb-a0e4d3246c33', 'dormant-account-reactivation', 1, 1, 'Reactivate a dormant account',
        'A person verifies the customer''s identity after activity on a dormant account and a supervisor approves or declines reactivation.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="dormant-account-reactivation-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="dormant-account-reactivation" name="Reactivate a dormant account" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure a dormant account is only reactivated after the customer&apos;
s
identity is verified and a supervisor approves.
Starts when: A person starts it by hand on a case raised by activity on a dormant account.
Produces: A reactivated account, an account kept dormant, or an account kept dormant because identity could not be verified.
Owner: Analysts verify identity and a supervisor approves reactivation.</bpmn:documentation>
<bpmn:startEvent id="start" name="Dormant account active"><bpmn:documentation>A person starts it by hand on a case raised by activity on a dormant account.</bpmn:documentation></bpmn:startEvent>
<bpmn:serviceTask id="gather" name="Read the case checklist" camunda:type="external" camunda:topic="jube.tool.CaseChecklistGet"><bpmn:documentation>Reads the checklist of the case so the verifier sees which checks are already done.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="gatherFailed" attachedToRef="gather"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="verify" name="Verify the customer&apos;s identity" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Contact the customer and verify their identity against the file. Choose Identity verified, or Could not verify and say why.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.outcomes" value="verified:Identity verified|failed:Could not verify"/><camunda:property name="jube.outcomeNeedsReason" value="failed"/><camunda:property name="jube.dueBusiness" value="PT4H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="route" name="Verified?" default="toApprove"><bpmn:documentation>Decides from the verification. If identity could not be verified the account stays dormant, anything else goes to approval.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="approve" name="Approve reactivation" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Read the verification and the activity that triggered this. Choose Reactivate or Keep dormant, and say why for the second. You must be a different person from the verifier.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.differentPerson" value="true"/><camunda:property name="jube.outcomes" value="reactivate:Reactivate the account|dormant:Keep dormant"/><camunda:property name="jube.outcomeNeedsReason" value="dormant"/><camunda:property name="jube.dueBusiness" value="PT4H"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:exclusiveGateway id="approveRoute" name="Reactivate?" default="toReactivated"><bpmn:documentation>Decides whether the supervisor approved. If not, the account stays dormant.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:endEvent id="doneReactivated" name="Account reactivated"><bpmn:documentation>The account was reactivated.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneDormant" name="Kept dormant"><bpmn:documentation>The account stays dormant.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneUnverified" name="Identity not verified, kept dormant"><bpmn:documentation>The customer could not be verified, so the account stays dormant.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="verify"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toVerify" sourceRef="gather" targetRef="verify"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="verify" targetRef="route"/>
<bpmn:sequenceFlow id="toUnverified" sourceRef="route" targetRef="doneUnverified" name="Could not verify"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty verify_outcome and verify_outcome eq 'failed'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApprove" sourceRef="route" targetRef="approve" name="Identity verified"/>
<bpmn:sequenceFlow id="toApproveRoute" sourceRef="approve" targetRef="approveRoute"/>
<bpmn:sequenceFlow id="toDormant" sourceRef="approveRoute" targetRef="doneDormant" name="Keep dormant"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty approve_outcome and approve_outcome eq 'dormant'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toReactivated" sourceRef="approveRoute" targetRef="doneReactivated" name="Reactivate the account"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="dormant-account-reactivation-diagram"><bpmndi:BPMNPlane id="dormant-account-reactivation-plane" bpmnElement="dormant-account-reactivation">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="verify-shape" bpmnElement="verify"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approve-shape" bpmnElement="approve"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approveRoute-shape" bpmnElement="approveRoute" isMarkerVisible="true"><dc:Bounds x="960" y="85" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneReactivated-shape" bpmnElement="doneReactivated"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneDormant-shape" bpmnElement="doneDormant"><dc:Bounds x="1137" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneUnverified-shape" bpmnElement="doneUnverified"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toVerify-edge" bpmnElement="toVerify"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toUnverified-edge" bpmnElement="toUnverified"><di:waypoint x="670" y="230"/><di:waypoint x="733" y="230"/><di:waypoint x="733" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprove-edge" bpmnElement="toApprove"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApproveRoute-edge" bpmnElement="toApproveRoute"><di:waypoint x="865" y="110"/><di:waypoint x="960" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDormant-edge" bpmnElement="toDormant"><di:waypoint x="1010" y="110"/><di:waypoint x="1073" y="110"/><di:waypoint x="1073" y="230"/><di:waypoint x="1137" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReactivated-edge" bpmnElement="toReactivated"><di:waypoint x="1010" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, 'ab9c770073377ac81e4b9bbb2dd071316314f602b3bd348336e4eba90ec10d9d', 4, 90, '["jube.tool.CaseChecklistGet"]', '[]', '[]', 'Administrator', 17, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('9d6a8279-1ce7-acbc-e30d-d1c85c60a20c', 'model-change-control', 1, 2, 'Control a model change',
        'A technical review and then a risk sign-off by two different people before a change to a model is approved through the ordinary approval service. Attach it to a model in place of Approve a change.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="model-change-control-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="model-change-control" name="Control a model change" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Puts a change to a model through a technical review and a risk sign-off by two different people before it is approved.
Starts when: A change to a model is sent for approval and a binding on the model starts this process for it.
Produces: The change is approved, rejected by either reviewer, or left for ordinary approval after seven days without a
        review.
        Owner : People holding the Administrator role review it.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Sent for approval"><bpmn : documentation>A change to a model is sent
        for approval and a binding on the model starts this process for it.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "technical" name = "Technical review" camunda : candidateGroups= "Administrator"><bpmn :
        documentation>Check what the change does,
        its version and its effect on the rest of the model. Approve it if it is sound, or reject it and say why.</ bpmn
        : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.differentPerson" value = "true" /><camunda : property name = "jube.due" value = "P2D" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "technicalTimeout" name = "P7D" attachedToRef= "technical"><bpmn : documentation>
        Waits seven days for the technical review.If nobody has reviewed the change by then it is left for ordinary
        approval.</ bpmn : documentation><bpmn : timerEventDefinition><bpmn : timeDuration>P7D</ bpmn : timeDuration></
        bpmn : timerEventDefinition></ bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "technicalRoute" name = "Rejected?" default = "toRisk"><bpmn : documentation>
        Decides whether the technical reviewer rejected the change.A rejection goes to Reject, anything else goes to the risk sign-off.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="risk" name="Risk sign-off" camunda:candidateGroups="Administrator"><bpmn:documentation>Check the change against the risk appetite and the model&apos;
s
purpose. Approve it if it may go live, or reject it and say why. You must be a different person from the technical reviewer.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.differentPerson" value="true"/><camunda:property name="jube.due" value="P2D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:boundaryEvent id="riskTimeout" name="P7D" attachedToRef="risk"><bpmn:documentation>Waits seven days for the risk sign-off. If nobody has signed it off by then it is left for ordinary approval.</bpmn:documentation><bpmn:timerEventDefinition><bpmn:timeDuration>P7D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>
<bpmn:exclusiveGateway id="riskRoute" name="Rejected?" default="toApprove"><bpmn:documentation>Decides whether the risk reviewer rejected the change. A rejection goes to Reject, anything else is approved.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="approve" name="Approve the change" camunda:type="external" camunda:topic="jube.tool.ApprovalApprove"><bpmn:documentation>Records the approval as each reviewer through the ordinary approval service, so a maker, a stale version or too few reviewers is refused.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="requiredApprovers">2</camunda:inputParameter></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="approveFailed" attachedToRef="approve"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="reject" name="Reject the change" camunda:type="external" camunda:topic="jube.tool.ApprovalReject"><bpmn:documentation>Rejects the change through the ordinary approval service with the reviewer&apos;s
reason.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="rejectFailed" attachedToRef="reject"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneApproved" name="Approved"><bpmn:documentation>The change was approved and is now in force.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Rejected"><bpmn:documentation>The change was rejected and stays as it was.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneWaiting" name="Left for ordinary approval"><bpmn:documentation>Nobody reviewed the change in time, so it is left for ordinary approval.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Could not settle"><bpmn:documentation>The rejection could not be recorded, so the process stops here and an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="approveError" sourceRef="approveFailed" targetRef="reject"/>
<bpmn:sequenceFlow id="rejectError" sourceRef="rejectFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="toTechnical" sourceRef="start" targetRef="technical"/>
<bpmn:sequenceFlow id="toTechnicalRoute" sourceRef="technical" targetRef="technicalRoute"/>
<bpmn:sequenceFlow id="technicalToReject" sourceRef="technicalRoute" targetRef="reject" name="Rejected by the technical reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty technical_outcome and technical_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toRisk" sourceRef="technicalRoute" targetRef="risk" name="Approved by the technical reviewer"/>
<bpmn:sequenceFlow id="technicalWaits" sourceRef="technicalTimeout" targetRef="doneWaiting"/>
<bpmn:sequenceFlow id="toRiskRoute" sourceRef="risk" targetRef="riskRoute"/>
<bpmn:sequenceFlow id="riskToReject" sourceRef="riskRoute" targetRef="reject" name="Rejected by the risk reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty risk_outcome and risk_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApprove" sourceRef="riskRoute" targetRef="approve" name="Approved by both reviewers"/>
<bpmn:sequenceFlow id="riskWaits" sourceRef="riskTimeout" targetRef="doneWaiting"/>
<bpmn:sequenceFlow id="approvedEnd" sourceRef="approve" targetRef="doneApproved"/>
<bpmn:sequenceFlow id="rejectedEnd" sourceRef="reject" targetRef="doneRejected"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="model-change-control-diagram"><bpmndi:BPMNPlane id="model-change-control-plane" bpmnElement="model-change-control">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="technical-shape" bpmnElement="technical"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="technicalTimeout-shape" bpmnElement="technicalTimeout"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="technicalRoute-shape" bpmnElement="technicalRoute" isMarkerVisible="true"><dc:Bounds x="450" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="risk-shape" bpmnElement="risk"><dc:Bounds x="595" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="riskTimeout-shape" bpmnElement="riskTimeout"><dc:Bounds x="613" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="riskRoute-shape" bpmnElement="riskRoute" isMarkerVisible="true"><dc:Bounds x="790" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approve-shape" bpmnElement="approve"><dc:Bounds x="935" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="approveFailed-shape" bpmnElement="approveFailed"><dc:Bounds x="953" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reject-shape" bpmnElement="reject"><dc:Bounds x="935" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rejectFailed-shape" bpmnElement="rejectFailed"><dc:Bounds x="953" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApproved-shape" bpmnElement="doneApproved"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="1137" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneWaiting-shape" bpmnElement="doneWaiting"><dc:Bounds x="457" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="1137" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="approveError-edge" bpmnElement="approveError"><di:waypoint x="971" y="168"/><di:waypoint x="971" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectError-edge" bpmnElement="rejectError"><di:waypoint x="971" y="408"/><di:waypoint x="971" y="470"/><di:waypoint x="1137" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTechnical-edge" bpmnElement="toTechnical"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTechnicalRoute-edge" bpmnElement="toTechnicalRoute"><di:waypoint x="355" y="230"/><di:waypoint x="450" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="technicalToReject-edge" bpmnElement="technicalToReject"><di:waypoint x="500" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRisk-edge" bpmnElement="toRisk"><di:waypoint x="500" y="230"/><di:waypoint x="595" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="technicalWaits-edge" bpmnElement="technicalWaits"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="470"/><di:waypoint x="457" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRiskRoute-edge" bpmnElement="toRiskRoute"><di:waypoint x="695" y="230"/><di:waypoint x="790" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="riskToReject-edge" bpmnElement="riskToReject"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="350"/><di:waypoint x="935" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApprove-edge" bpmnElement="toApprove"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="riskWaits-edge" bpmnElement="riskWaits"><di:waypoint x="631" y="288"/><di:waypoint x="631" y="470"/><di:waypoint x="457" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="approvedEnd-edge" bpmnElement="approvedEnd"><di:waypoint x="1035" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectedEnd-edge" bpmnElement="rejectedEnd"><di:waypoint x="1035" y="350"/><di:waypoint x="1137" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '984ce4319c22d10e37456c05799bb5e293114a7c959b916646249e4ddaeff490', 4, 90, '["jube.tool.ApprovalApprove","jube.tool.ApprovalReject"]', '[]', '[]', 'Administrator', 18, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('3766704c-9121-8325-d6c6-fde3d7c25366', 'rule-tuning-approval', 1, 1, 'Approve a rule tuning',
        'Records the backtest evidence for a proposed change to a rule threshold, then a supervisor approves, rejects or approves a trial, and the change is made under the ordinary approval rules.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="rule-tuning-approval-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="rule-tuning-approval" name="Approve a rule tuning" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure a change to a rule threshold is backed by evidence and approved by someone other than its proposer.
Starts when: A person starts it by hand on a case that records a proposed rule change.
Produces: An approved tuning that is then made, an approved trial in shadow, or a rejected proposal.
        Owner : Analysts record the evidence and a supervisor decides.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Tuning proposed"><bpmn : documentation>A person starts it by hand on a
        case that records a proposed rule change.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "gather" name = "Read the case summary" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSummaryGet"><bpmn : documentation>Reads the summary of the case so the evidence is recorded
        against what the proposal says.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda
        : inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "gatherFailed" attachedToRef= "gather"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="evidence" name="Record the backtest evidence" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Run a backtest of the proposed threshold on the model, then
        record the alerts it would have added and removed, and the fraud it would have caught or missed, in a case note.
        Press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.due" value = "P2D" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : userTask id= "decide" name = "Decide on the tuning" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>Read the evidence.Choose Approve the tuning,
        Approve a trial in shadow, or Reject the tuning, and say why for the last two.You must be a different person
        from the proposer.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property
        name = "jube.differentPerson" value = "true" /><camunda : property name = "jube.outcomes" value =
        "approved:Approve the tuning|trial:Approve a trial in shadow|rejected:Reject the tuning" /><camunda : property
        name = "jube.outcomeNeedsReason" value = "trial,rejected" /><camunda : property name = "jube.due" value = "P1D"
        /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Decision?" default = "toApply"><bpmn : documentation>Decides
        from the supervisor & apos;
s
choice. A trial goes to a shadow trial, a rejection ends the process, and anything else is made.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="apply" name="Make the change" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Make the approved change to the rule under the ordinary approval rules, note the version in a case note and press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P1D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:userTask id="shadow" name="Run the trial in shadow" camunda:candidateGroups="Process Analyst,Process Supervisor,Administrator"><bpmn:documentation>Put the proposed rule in shadow beside the live one, watch it for a week and record what you saw in a case note. Press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P7D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:endEvent id="doneApplied" name="Tuning made"><bpmn:documentation>The tuning was approved and made.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneTrial" name="Trial run in shadow"><bpmn:documentation>The tuning is running in shadow so its effect can be seen before it goes live.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Tuning rejected"><bpmn:documentation>The tuning was rejected and nothing changed.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="evidence"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toEvidence" sourceRef="gather" targetRef="evidence"/>
<bpmn:sequenceFlow id="toDecide" sourceRef="evidence" targetRef="decide"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="decide" targetRef="route"/>
<bpmn:sequenceFlow id="toShadow" sourceRef="route" targetRef="shadow" name="Approve a trial in shadow"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty decide_outcome and decide_outcome eq 'trial'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toRejected" sourceRef="route" targetRef="doneRejected" name="Reject the tuning"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty decide_outcome and decide_outcome eq 'rejected'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApply" sourceRef="route" targetRef="apply" name="Approve the tuning"/>
<bpmn:sequenceFlow id="toApplied" sourceRef="apply" targetRef="doneApplied"/>
<bpmn:sequenceFlow id="toTrial" sourceRef="shadow" targetRef="doneTrial"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="rule-tuning-approval-diagram"><bpmndi:BPMNPlane id="rule-tuning-approval-plane" bpmnElement="rule-tuning-approval">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="evidence-shape" bpmnElement="evidence"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="decide-shape" bpmnElement="decide"><dc:Bounds x="595" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="790" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="apply-shape" bpmnElement="apply"><dc:Bounds x="935" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="shadow-shape" bpmnElement="shadow"><dc:Bounds x="935" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApplied-shape" bpmnElement="doneApplied"><dc:Bounds x="1137" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneTrial-shape" bpmnElement="doneTrial"><dc:Bounds x="1137" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="967" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEvidence-edge" bpmnElement="toEvidence"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toDecide-edge" bpmnElement="toDecide"><di:waypoint x="525" y="230"/><di:waypoint x="595" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="695" y="230"/><di:waypoint x="790" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toShadow-edge" bpmnElement="toShadow"><di:waypoint x="840" y="230"/><di:waypoint x="935" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRejected-edge" bpmnElement="toRejected"><di:waypoint x="840" y="230"/><di:waypoint x="903" y="230"/><di:waypoint x="903" y="350"/><di:waypoint x="967" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApply-edge" bpmnElement="toApply"><di:waypoint x="840" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="110"/><di:waypoint x="935" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApplied-edge" bpmnElement="toApplied"><di:waypoint x="1035" y="110"/><di:waypoint x="1137" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTrial-edge" bpmnElement="toTrial"><di:waypoint x="1035" y="230"/><di:waypoint x="1137" y="230"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '30f2a4dd8c250bdd655829b3ee9771e5fcd3b5613c7aef1f42dd9e76b8eee786', 4, 90, '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 19, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('53af7ff9-19fe-941e-b053-ef08e6483ee9', 'case-qa-sampling', 1, 1, 'Sample a case for quality',
        'A supervisor scores a sampled case against the standard and, where it falls short, the case is corrected or the coaching given is recorded.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="case-qa-sampling-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="case-qa-sampling" name="Sample a case for quality" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Scores a sampled case against the quality standard and makes sure a shortfall is corrected or coached.
Starts when: A person starts it by hand on a case chosen for quality sampling.
Produces: A case that meets the standard, a corrected case, or a recorded piece of coaching.
        Owner : A supervisor scores within three working days.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Case sampled"><bpmn : documentation>A person starts it by hand on a
        case chosen for quality sampling.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : serviceTask id= "gather" name = "Read the case summary" camunda : type = "external" camunda : topic=
        "jube.tool.CaseSummaryGet"><bpmn : documentation>Reads the summary of the case so the scorer sees what was
        decided and why.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda :
        inputParameter name = "caseId" jube : variable= "caseId" /></ camunda : inputOutput></ bpmn :
        extensionElements></ bpmn : serviceTask>
           <bpmn : boundaryEvent id= "gatherFailed" attachedToRef= "gather"><bpmn : documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="score" name="Score the case" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Read the notes,
        the evidence and the decision. Choose Meets the standard, Pass with coaching, or Fails the standard, and say
        what was wrong for the last two.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda
        : property name = "jube.outcomes" value =
        "pass:Meets the standard|coaching:Pass with coaching|fail:Fails the standard" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "coaching,fail" /><camunda : property name = "jube.dueBusiness" value =
        "PT24H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Score?" default = "toPassed"><bpmn : documentation>Decides from
        the score.A failure goes back for correction, coaching is recorded, and anything else passes.</ bpmn :
        documentation></ bpmn : exclusiveGateway>
           <bpmn : userTask id= "correct" name = "Correct the case" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>The case failed the standard.Correct
        what the scorer found wrong, record it in a case note and press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P1D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:userTask id="coach" name="Record the coaching" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>Talk the analyst through what could be better,
        record what you said in a case note and press Done.</bpmn:documentation><bpmn:extensionElements><camunda:properties><camunda:property name="jube.due" value="P3D"/></camunda:properties></bpmn:extensionElements></bpmn:userTask>
<bpmn:endEvent id="donePassed" name="Meets the standard"><bpmn:documentation>The case meets the quality standard.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneCorrected" name="Corrected"><bpmn:documentation>The case was corrected.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneCoached" name="Passed with coaching"><bpmn:documentation>The case passed and coaching was recorded for the analyst.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="score"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toScore" sourceRef="gather" targetRef="score"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="score" targetRef="route"/>
<bpmn:sequenceFlow id="toCorrect" sourceRef="route" targetRef="correct" name="Fails the standard"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty score_outcome and score_outcome eq 'fail'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toCoach" sourceRef="route" targetRef="coach" name="Pass with coaching"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty score_outcome and score_outcome eq 'coaching'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toPassed" sourceRef="route" targetRef="donePassed" name="Meets the standard"/>
<bpmn:sequenceFlow id="toCorrected" sourceRef="correct" targetRef="doneCorrected"/>
<bpmn:sequenceFlow id="toCoached" sourceRef="coach" targetRef="doneCoached"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="case-qa-sampling-diagram"><bpmndi:BPMNPlane id="case-qa-sampling-plane" bpmnElement="case-qa-sampling">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="score-shape" bpmnElement="score"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="correct-shape" bpmnElement="correct"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="coach-shape" bpmnElement="coach"><dc:Bounds x="765" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="donePassed-shape" bpmnElement="donePassed"><dc:Bounds x="797" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneCorrected-shape" bpmnElement="doneCorrected"><dc:Bounds x="967" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneCoached-shape" bpmnElement="doneCoached"><dc:Bounds x="967" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toScore-edge" bpmnElement="toScore"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCorrect-edge" bpmnElement="toCorrect"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCoach-edge" bpmnElement="toCoach"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="350"/><di:waypoint x="765" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toPassed-edge" bpmnElement="toPassed"><di:waypoint x="670" y="230"/><di:waypoint x="797" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCorrected-edge" bpmnElement="toCorrected"><di:waypoint x="865" y="110"/><di:waypoint x="967" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toCoached-edge" bpmnElement="toCoached"><di:waypoint x="865" y="350"/><di:waypoint x="967" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '77989d55421ceb06a62f03a679f7485e7bd6d94b32565c6eb46ba39516bfdff5', 4, 90,
        '["jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 20, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('cedb978a-4244-cf47-da47-9703b86c6952', 'alert-backlog-escalation', 1, 1,
        'Escalate an alert nobody has picked up',
        'An alert must be picked up within two minutes in this training copy. After thirty minutes a supervisor reassigns it or escalates it.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="alert-backlog-escalation-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="alert-backlog-escalation" name="Escalate an alert nobody has picked up" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure an alert that nobody has picked up is reassigned or escalated.
Starts when: A person starts it by hand on a case, or a hook starts it from a case event.
        Produces : An alert picked up in time, or one reassigned or escalated by a supervisor after thirty minutes.
        Owner : Analysts pick up, and a supervisor deals with what is left.The two minute pick up time is a training
        setting.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Alert waiting"><bpmn : documentation>A person starts it by hand on a
        case, or a hook starts it from a case event.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "pickup" name = "Pick up the alert" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Take the alert, read it and begin work
        on it, then press Done to say it has been picked up.</ bpmn : documentation><bpmn : extensionElements><camunda :
        properties><camunda : property name = "jube.due" value = "PT2M" /></ camunda : properties></ bpmn :
        extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "late" name = "PT30M" attachedToRef= "pickup"><bpmn : documentation>Waits thirty
        minutes for someone to pick the alert up.If nobody has by then it goes to a supervisor.</ bpmn : documentation><
        bpmn : timerEventDefinition><bpmn : timeDuration>PT30M</ bpmn : timeDuration></ bpmn : timerEventDefinition></
        bpmn : boundaryEvent>
           <bpmn : userTask id= "escalate" name = "Reassign or escalate the alert" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>Nobody has picked this alert up.Give it to an analyst
        with capacity, or escalate it to the head of fraud, and say what you did.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.outcomes" value =
        "reassigned:Reassigned to an analyst|escalated:Escalated to the head of fraud" /><camunda : property name =
        "jube.outcomeNeedsReason" value = "escalated" /><camunda : property name = "jube.due" value = "PT1H" /></
        camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : endEvent id= "donePicked" name = "Picked up"><bpmn : documentation>An analyst picked the alert up.</
        bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneReassigned" name = "Reassigned"><bpmn : documentation>The alert was given to an
        analyst to work.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneEscalated" name = "Escalated"><bpmn : documentation>The alert was escalated to the
        head of fraud because nobody had picked it up.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : exclusiveGateway id= "route" name = "Escalated?" default = "toReassigned"><bpmn : documentation>
        Decides from the supervisor & apos;
s
choice. Escalation ends as escalated, anything else as reassigned.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:sequenceFlow id="toPickup" sourceRef="start" targetRef="pickup"/>
<bpmn:sequenceFlow id="toPicked" sourceRef="pickup" targetRef="donePicked"/>
<bpmn:sequenceFlow id="toEscalate" sourceRef="late" targetRef="escalate"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="escalate" targetRef="route"/>
<bpmn:sequenceFlow id="toEscalated" sourceRef="route" targetRef="doneEscalated" name="Escalated to the head of fraud"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty escalate_outcome and escalate_outcome eq 'escalated'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toReassigned" sourceRef="route" targetRef="doneReassigned" name="Reassigned to an analyst"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="alert-backlog-escalation-diagram"><bpmndi:BPMNPlane id="alert-backlog-escalation-plane" bpmnElement="alert-backlog-escalation">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="pickup-shape" bpmnElement="pickup"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="late-shape" bpmnElement="late"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="escalate-shape" bpmnElement="escalate"><dc:Bounds x="425" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="donePicked-shape" bpmnElement="donePicked"><dc:Bounds x="457" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneReassigned-shape" bpmnElement="doneReassigned"><dc:Bounds x="627" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneEscalated-shape" bpmnElement="doneEscalated"><dc:Bounds x="627" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="toPickup-edge" bpmnElement="toPickup"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toPicked-edge" bpmnElement="toPicked"><di:waypoint x="355" y="230"/><di:waypoint x="457" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEscalate-edge" bpmnElement="toEscalate"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="350"/><di:waypoint x="425" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="350"/><di:waypoint x="572" y="350"/><di:waypoint x="572" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toEscalated-edge" bpmnElement="toEscalated"><di:waypoint x="670" y="230"/><di:waypoint x="648" y="230"/><di:waypoint x="648" y="470"/><di:waypoint x="627" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReassigned-edge" bpmnElement="toReassigned"><di:waypoint x="670" y="230"/><di:waypoint x="648" y="230"/><di:waypoint x="648" y="350"/><di:waypoint x="627" y="350"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '0086a79761d0e2ef22ac278fe106cf4a809c9687538314fe5ff2f1240120d7bb', 4, 90, '[]', '[]', '[]', 'Administrator', 21, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('f08ff5d3-4c34-0d82-56db-837b535e9694', 'payment-hold-decision', 1, 1, 'Decide on a held payment',
        'Lists the held payments of the case, then two different people review the request to release or refuse the payment and both must approve before it is applied. Bind it to payment hold release and refusal with two reviewers needed.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="payment-hold-decision-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="payment-hold-decision" name="Decide on a held payment" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Makes sure a payment held for review is released or refused only after two different people have looked at it.
Starts when: Someone asks to release or refuse a held payment and a binding on the case workflow starts this process for it.
Produces: The release or refusal is applied, rejected by either reviewer, expired after eight hours, or marked as could
        not settle.
        Owner : People holding the Administrator role review it within an hour each.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Hold decision requested"><bpmn : documentation>Someone asks to release
        or refuse a held payment and a binding on the case workflow starts this process for it.</ bpmn : documentation><
        / bpmn : startEvent>
           <bpmn : serviceTask id= "list" name = "List the held payments" camunda : type = "external" camunda : topic=
        "jube.tool.CaseHoldList"><bpmn : documentation>Lists the payments held on the case, with the range that held
        each and its deadline, so both reviewers see the same facts.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="listFailed" attachedToRef="list"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:userTask id="first" name="First review" camunda:candidateGroups="Administrator"><bpmn:documentation>Read the held payment,
        its deadline and the reason given. Approve if the decision should go ahead, or reject it and say why.A second
        person reviews it after you.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda :
        property name = "jube.differentPerson" value = "true" /><camunda : property name = "jube.due" value = "PT1H" /><
        / camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "firstTimeout" name = "PT8H" attachedToRef= "first"><bpmn : documentation>Waits
        eight hours for the first review.If nobody has reviewed the request by then it expires and the payment stays
        held.</ bpmn : documentation><bpmn : timerEventDefinition><bpmn : timeDuration>PT8H</ bpmn : timeDuration></
        bpmn : timerEventDefinition></ bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "firstRoute" name = "Rejected?" default = "toSecond"><bpmn : documentation>
        Decides whether the first reviewer rejected the request.A rejection goes to Reject, anything else goes to the second review.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="second" name="Second review" camunda:candidateGroups="Administrator"><bpmn:documentation>The first reviewer approved the request. Read the held payment again and approve if it should go ahead, or
        reject it and say why.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda :
        property name = "jube.differentPerson" value = "true" /><camunda : property name = "jube.due" value = "PT1H" /><
        / camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : boundaryEvent id= "secondTimeout" name = "PT8H" attachedToRef= "second"><bpmn : documentation>Waits
        eight hours for the second review.If nobody has reviewed the request by then it expires and the payment stays
        held.</ bpmn : documentation><bpmn : timerEventDefinition><bpmn : timeDuration>PT8H</ bpmn : timeDuration></
        bpmn : timerEventDefinition></ bpmn : boundaryEvent>
           <bpmn : exclusiveGateway id= "secondRoute" name = "Rejected?" default = "toApply"><bpmn : documentation>
        Decides whether the second reviewer rejected the request.A rejection goes to Reject, anything else is applied.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:serviceTask id="apply" name="Apply the decision" camunda:type="external" camunda:topic="jube.tool.DecisionApply"><bpmn:documentation>Applies the release or refusal to the held payment once two people other than the requester have approved it.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="requiredApprovers">2</camunda:inputParameter></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="applyFailed" attachedToRef="apply"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="reject" name="Reject the request" camunda:type="external" camunda:topic="jube.tool.DecisionReject"><bpmn:documentation>Rejects the request and tells the person who made it. The payment stays held.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="rejectFailed" attachedToRef="reject"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="expire" name="Expire the request" camunda:type="external" camunda:topic="jube.decision.expire"><bpmn:documentation>Expires the request because nobody reviewed it in time. The payment stays held.</bpmn:documentation></bpmn:serviceTask>
<bpmn:boundaryEvent id="expireFailed" attachedToRef="expire"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneApplied" name="Applied"><bpmn:documentation>The decision was applied and the payment hold was dealt with.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneRejected" name="Rejected"><bpmn:documentation>The request was rejected and the person who made it was told.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneExpired" name="Expired"><bpmn:documentation>Nobody reviewed the request in time, so it expired.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Could not settle"><bpmn:documentation>The request could not be settled, so the process stops here and an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="listError" sourceRef="listFailed" targetRef="first"/>
<bpmn:sequenceFlow id="applyError" sourceRef="applyFailed" targetRef="reject"/>
<bpmn:sequenceFlow id="rejectError" sourceRef="rejectFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="expireError" sourceRef="expireFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="toList" sourceRef="start" targetRef="list"/>
<bpmn:sequenceFlow id="toFirst" sourceRef="list" targetRef="first"/>
<bpmn:sequenceFlow id="toFirstRoute" sourceRef="first" targetRef="firstRoute"/>
<bpmn:sequenceFlow id="firstToReject" sourceRef="firstRoute" targetRef="reject" name="Rejected by the first reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty first_outcome and first_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toSecond" sourceRef="firstRoute" targetRef="second" name="Approved by the first reviewer"/>
<bpmn:sequenceFlow id="toSecondRoute" sourceRef="second" targetRef="secondRoute"/>
<bpmn:sequenceFlow id="secondToReject" sourceRef="secondRoute" targetRef="reject" name="Rejected by the second reviewer"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty second_outcome and second_outcome eq 'reject'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toApply" sourceRef="secondRoute" targetRef="apply" name="Approved by both reviewers"/>
<bpmn:sequenceFlow id="firstExpires" sourceRef="firstTimeout" targetRef="expire"/>
<bpmn:sequenceFlow id="secondExpires" sourceRef="secondTimeout" targetRef="expire"/>
<bpmn:sequenceFlow id="appliedEnd" sourceRef="apply" targetRef="doneApplied"/>
<bpmn:sequenceFlow id="rejectedEnd" sourceRef="reject" targetRef="doneRejected"/>
<bpmn:sequenceFlow id="expiredEnd" sourceRef="expire" targetRef="doneExpired"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="payment-hold-decision-diagram"><bpmndi:BPMNPlane id="payment-hold-decision-plane" bpmnElement="payment-hold-decision">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="list-shape" bpmnElement="list"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="listFailed-shape" bpmnElement="listFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="first-shape" bpmnElement="first"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="firstTimeout-shape" bpmnElement="firstTimeout"><dc:Bounds x="443" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="firstRoute-shape" bpmnElement="firstRoute" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="second-shape" bpmnElement="second"><dc:Bounds x="765" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="secondTimeout-shape" bpmnElement="secondTimeout"><dc:Bounds x="783" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="secondRoute-shape" bpmnElement="secondRoute" isMarkerVisible="true"><dc:Bounds x="960" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="apply-shape" bpmnElement="apply"><dc:Bounds x="1105" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="applyFailed-shape" bpmnElement="applyFailed"><dc:Bounds x="1123" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="reject-shape" bpmnElement="reject"><dc:Bounds x="1105" y="310" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="rejectFailed-shape" bpmnElement="rejectFailed"><dc:Bounds x="1123" y="372" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expire-shape" bpmnElement="expire"><dc:Bounds x="595" y="430" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="expireFailed-shape" bpmnElement="expireFailed"><dc:Bounds x="613" y="492" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneApplied-shape" bpmnElement="doneApplied"><dc:Bounds x="1307" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRejected-shape" bpmnElement="doneRejected"><dc:Bounds x="1307" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneExpired-shape" bpmnElement="doneExpired"><dc:Bounds x="797" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="1307" y="452" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="listError-edge" bpmnElement="listError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="applyError-edge" bpmnElement="applyError"><di:waypoint x="1141" y="168"/><di:waypoint x="1141" y="350"/><di:waypoint x="1105" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectError-edge" bpmnElement="rejectError"><di:waypoint x="1141" y="408"/><di:waypoint x="1141" y="470"/><di:waypoint x="1307" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expireError-edge" bpmnElement="expireError"><di:waypoint x="631" y="528"/><di:waypoint x="631" y="470"/><di:waypoint x="1307" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toList-edge" bpmnElement="toList"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFirst-edge" bpmnElement="toFirst"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toFirstRoute-edge" bpmnElement="toFirstRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="firstToReject-edge" bpmnElement="firstToReject"><di:waypoint x="670" y="230"/><di:waypoint x="887" y="230"/><di:waypoint x="887" y="350"/><di:waypoint x="1105" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSecond-edge" bpmnElement="toSecond"><di:waypoint x="670" y="230"/><di:waypoint x="765" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSecondRoute-edge" bpmnElement="toSecondRoute"><di:waypoint x="865" y="230"/><di:waypoint x="960" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="secondToReject-edge" bpmnElement="secondToReject"><di:waypoint x="1010" y="230"/><di:waypoint x="1057" y="230"/><di:waypoint x="1057" y="350"/><di:waypoint x="1105" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toApply-edge" bpmnElement="toApply"><di:waypoint x="1010" y="230"/><di:waypoint x="1057" y="230"/><di:waypoint x="1057" y="110"/><di:waypoint x="1105" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="firstExpires-edge" bpmnElement="firstExpires"><di:waypoint x="461" y="288"/><di:waypoint x="461" y="470"/><di:waypoint x="595" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="secondExpires-edge" bpmnElement="secondExpires"><di:waypoint x="801" y="288"/><di:waypoint x="801" y="470"/><di:waypoint x="595" y="470"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="appliedEnd-edge" bpmnElement="appliedEnd"><di:waypoint x="1205" y="110"/><di:waypoint x="1307" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="rejectedEnd-edge" bpmnElement="rejectedEnd"><di:waypoint x="1205" y="350"/><di:waypoint x="1307" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="expiredEnd-edge" bpmnElement="expiredEnd"><di:waypoint x="695" y="470"/><di:waypoint x="797" y="470"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '724084df81bfc8e2a897c9ffd2ab13b5e69383e1abcbacb078627bba1e942e00', 4, 90,
        '["jube.decision.expire","jube.tool.CaseHoldList","jube.tool.DecisionApply","jube.tool.DecisionReject"]', '[]',
        '[]', 'Administrator', 22, now() at time zone 'utc', 'Administrator',
        0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('5ebdd266-cd7f-96c8-bca1-63b725b34085', 'intake-form-routing', 1, 1, 'Intake form then route',
        'A person completes an intake form on the case. The answers become process variables and decide whether the case goes to an urgent review within an hour or a routine review within a day.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="intake-form-routing-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="intake-form-routing" name="Intake form then route" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Collects the facts of an intake on a case form and routes the case by what was recorded.
Starts when: A person starts it by hand on a case.
Produces: An urgent review within an hour or a routine review within a day, chosen from the form.
Owner: Analysts complete the intake, and a supervisor takes an urgent review.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Intake needed"><bpmn : documentation>A person starts it by hand on a
        case.</ bpmn : documentation></ bpmn : startEvent>
           <bpmn : userTask id= "intake" name = "Complete the intake form" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator" camunda : formKey=
        "jube-case-form:3c8a5f17-92b4-4d6e-8e21-6a0d4b7c9e53"><bpmn : documentation>Open the form,
        record whether you reached the customer and how urgent the case is, summarise what you learned, and submit it.</
        bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property name =
        "jube.formVariables" value = "contacted=contacted|urgency=urgency" /><camunda : property name =
        "jube.dueBusiness" value = "PT4H" /></ camunda : properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : exclusiveGateway id= "route" name = "Urgent?" default = "toRoutine"><bpmn : documentation>Decides
        from the urgency recorded on the form.Urgent goes to an urgent review, anything else to a routine review.</bpmn:documentation></bpmn:exclusiveGateway>
<bpmn:userTask id="urgent" name="Urgent review" camunda:candidateGroups="Process Supervisor,Administrator"><bpmn:documentation>The intake form says this case is urgent. Review it now,
        decide what happens next and record the decision in a case note, then press Done.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.due" value = "PT1H" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : userTask id= "routine" name = "Routine review" camunda : candidateGroups=
        "Process Analyst,Process Supervisor,Administrator"><bpmn : documentation>Review the case,
        decide what happens next and record the decision in a case note, then press Done.</ bpmn : documentation><bpmn :
        extensionElements><camunda : properties><camunda : property name = "jube.due" value = "P1D" /></ camunda :
        properties></ bpmn : extensionElements></ bpmn : userTask>
           <bpmn : endEvent id= "doneUrgent" name = "Urgent review done"><bpmn : documentation>The urgent review was
        done.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneRoutine" name = "Routine review done"><bpmn : documentation>The routine review was
        done.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : sequenceFlow id= "toIntake" sourceRef= "start" targetRef= "intake" />
           <bpmn : sequenceFlow id= "toRoute" sourceRef= "intake" targetRef= "route" />
           <bpmn : sequenceFlow id= "toUrgent" sourceRef= "route" targetRef= "urgent" name = "Urgent"><bpmn :
        conditionExpression xsi : type = "bpmn:tFormalExpression">not empty urgency and urgency eq 'urgent'</ bpmn :
        conditionExpression></ bpmn : sequenceFlow>
           <bpmn : sequenceFlow id= "toRoutine" sourceRef= "route" targetRef= "routine" name = "Routine" />
           <bpmn : sequenceFlow id= "urgentEnd" sourceRef= "urgent" targetRef= "doneUrgent" />
           <bpmn : sequenceFlow id= "routineEnd" sourceRef= "routine" targetRef= "doneRoutine" />
           </ bpmn : process>
           <bpmndi : BPMNDiagram id= "intake-form-routing-diagram"><bpmndi : BPMNPlane id= "intake-form-routing-plane"
        bpmnElement= "intake-form-routing">
           <bpmndi : BPMNShape id= "start-shape" bpmnElement= "start"><dc : Bounds x= "117" y= "212" width= "36" height=
        "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "intake-shape" bpmnElement= "intake"><dc : Bounds x= "255" y= "190" width= "100"
        height= "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "route-shape" bpmnElement= "route" isMarkerVisible= "true"><dc : Bounds x= "450" y=
        "205" width= "50" height= "50" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "urgent-shape" bpmnElement= "urgent"><dc : Bounds x= "595" y= "70" width= "100"
        height= "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "routine-shape" bpmnElement= "routine"><dc : Bounds x= "595" y= "310" width= "100"
        height= "80" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "doneUrgent-shape" bpmnElement= "doneUrgent"><dc : Bounds x= "797" y= "92" width=
        "36" height= "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNShape id= "doneRoutine-shape" bpmnElement= "doneRoutine"><dc : Bounds x= "797" y= "332" width=
        "36" height= "36" /></ bpmndi : BPMNShape>
           <bpmndi : BPMNEdge id= "toIntake-edge" bpmnElement= "toIntake"><di : waypoint x= "153" y= "230" /><di :
        waypoint x= "255" y= "230" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "toRoute-edge" bpmnElement= "toRoute"><di : waypoint x= "355" y= "230" /><di :
        waypoint x= "450" y= "230" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "toUrgent-edge" bpmnElement= "toUrgent"><di : waypoint x= "500" y= "230" /><di :
        waypoint x= "547" y= "230" /><di : waypoint x= "547" y= "110" /><di : waypoint x= "595" y= "110" /></ bpmndi :
        BPMNEdge>
           <bpmndi : BPMNEdge id= "toRoutine-edge" bpmnElement= "toRoutine"><di : waypoint x= "500" y= "230" /><di :
        waypoint x= "547" y= "230" /><di : waypoint x= "547" y= "350" /><di : waypoint x= "595" y= "350" /></ bpmndi :
        BPMNEdge>
           <bpmndi : BPMNEdge id= "urgentEnd-edge" bpmnElement= "urgentEnd"><di : waypoint x= "695" y= "110" /><di :
        waypoint x= "797" y= "110" /></ bpmndi : BPMNEdge>
           <bpmndi : BPMNEdge id= "routineEnd-edge" bpmnElement= "routineEnd"><di : waypoint x= "695" y= "350" /><di :
        waypoint x= "797" y= "350" /></ bpmndi : BPMNEdge>
           </ bpmndi : BPMNPlane></ bpmndi : BPMNDiagram>
           </ bpmn : definitions>$jube_default_process$,
        'e512bfe4d81a4140e0a9b36d994a66b5f9c31dcb80364d0d65285149e823d323', 4, 90, '[]', '[]', '[]', 'Administrator',
        23, now() at time zone 'utc', 'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('6e1bb559-1015-9712-c2e5-3894fea904e5', 'case-evidence-snapshot', 1, 1, 'Take an evidence snapshot',
        'Reads the case summary and looks for similar cases without any person involved, so a case carries a record of what Jube knew when it ran. It ends by itself within seconds.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="case-evidence-snapshot-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="case-evidence-snapshot" name="Take an evidence snapshot" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Records what Jube knew about a case at the moment it ran, without any person&apos;
s
help.
Starts when: A person starts it by hand on a case, or a hook starts it from a case event.
Produces: A snapshot taken, a partial snapshot, or a note that the snapshot could not be taken.
Owner: Nobody: the process runs by itself and ends within seconds.</bpmn:documentation>
<bpmn:startEvent id="start" name="Snapshot requested"><bpmn:documentation>A person starts it by hand on a case, or a hook starts it from a case event.</bpmn:documentation></bpmn:startEvent>
<bpmn:serviceTask id="summary" name="Read the case summary" camunda:type="external" camunda:topic="jube.tool.CaseSummaryGet"><bpmn:documentation>Reads the summary of the case so the snapshot records its state.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="summaryFailed" attachedToRef="summary"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="similar" name="Look for similar cases" camunda:type="external" camunda:topic="jube.tool.CaseSimilarityGet"><bpmn:documentation>Finds cases that look like this one so the snapshot records what was alike.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="similarFailed" attachedToRef="similar"><bpmn:documentation>If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:endEvent id="doneTaken" name="Snapshot taken"><bpmn:documentation>The evidence snapshot was taken in full.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="donePartial" name="Partial snapshot"><bpmn:documentation>The snapshot was taken without the similar cases because that lookup failed.</bpmn:documentation></bpmn:endEvent>
<bpmn:endEvent id="doneFailed" name="Snapshot could not be taken"><bpmn:documentation>The snapshot could not be taken, so an incident is raised for someone to retry.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="summaryError" sourceRef="summaryFailed" targetRef="doneFailed"/>
<bpmn:sequenceFlow id="similarError" sourceRef="similarFailed" targetRef="donePartial"/>
<bpmn:sequenceFlow id="toSummary" sourceRef="start" targetRef="summary"/>
<bpmn:sequenceFlow id="toSimilar" sourceRef="summary" targetRef="similar"/>
<bpmn:sequenceFlow id="toTaken" sourceRef="similar" targetRef="doneTaken"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="case-evidence-snapshot-diagram"><bpmndi:BPMNPlane id="case-evidence-snapshot-plane" bpmnElement="case-evidence-snapshot">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="summary-shape" bpmnElement="summary"><dc:Bounds x="255" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="summaryFailed-shape" bpmnElement="summaryFailed"><dc:Bounds x="273" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similar-shape" bpmnElement="similar"><dc:Bounds x="425" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="similarFailed-shape" bpmnElement="similarFailed"><dc:Bounds x="443" y="132" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneTaken-shape" bpmnElement="doneTaken"><dc:Bounds x="627" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="donePartial-shape" bpmnElement="donePartial"><dc:Bounds x="627" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneFailed-shape" bpmnElement="doneFailed"><dc:Bounds x="627" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="summaryError-edge" bpmnElement="summaryError"><di:waypoint x="291" y="168"/><di:waypoint x="291" y="350"/><di:waypoint x="627" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="similarError-edge" bpmnElement="similarError"><di:waypoint x="461" y="168"/><di:waypoint x="461" y="230"/><di:waypoint x="627" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSummary-edge" bpmnElement="toSummary"><di:waypoint x="153" y="110"/><di:waypoint x="255" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toSimilar-edge" bpmnElement="toSimilar"><di:waypoint x="355" y="110"/><di:waypoint x="425" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toTaken-edge" bpmnElement="toTaken"><di:waypoint x="525" y="110"/><di:waypoint x="627" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '504477b0f990576ea11d47a47cbf4e984a72913ac7493e265e41419dec6a2875', 4, 90, '["jube.tool.CaseSimilarityGet","jube.tool.CaseSummaryGet"]', '[]', '[]', 'Administrator', 24, now() at time zone 'utc', 'Administrator', 0)
ON CONFLICT ("KindId", "Key") DO NOTHING;

INSERT INTO "DefaultProcessDefinition" ("Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content",
                                        "ContentHash", "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson",
                                        "CalledKeysJson", "DecisionKeysJson", "RunAsUser", "SortOrder", "CreatedDate",
                                        "CreatedUser", "Deleted")
VALUES ('5a36ad39-1136-ce77-668d-ecdf08536d1d', 'case-summary-by-language-model', 1, 1,
        'Summarise a case with the language model',
        'Asks the language model for a short summary and an urgency for a new case and gives a supervisor the urgent ones. Attach it to the Case created case event; where the model cannot be asked it ends saying so.',
        $jube_default_process$ < ?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" xmlns:bpmndi="http://www.omg.org/spec/BPMN/20100524/DI" xmlns:dc="http://www.omg.org/spec/DD/20100524/DC" xmlns:di="http://www.omg.org/spec/DD/20100524/DI" xmlns:camunda="http://camunda.org/schema/1.0/bpmn" xmlns:jube="http://jube.io/schema/process/1.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" id="case-summary-by-language-model-definitions" targetNamespace="http://jube.io/process/library">
<bpmn:process id="case-summary-by-language-model" name="Summarise a case with the language model" isExecutable="true" camunda:historyTimeToLive="90">
<bpmn:documentation>Purpose: Writes a short summary of a new case with one direct request to the language model and routes on the urgency it reports.
Starts when: The Case created case event starts it, which supplies the case key value, status and priority.
        Produces: A summary saved with the process, a supervisor task for an urgent case, or an end saying no summary
        could be written.
        Owner : Supervisors read an urgent summary within two working hours.</ bpmn : documentation>
           <bpmn : startEvent id= "start" name = "Case created"><bpmn : documentation>The Case created case event starts
        it, which supplies the case key value, status and priority. < / bpmn:documentation></bpmn:startEvent>
<bpmn:serviceTask id="gather" name="Read the case summary" camunda:type="external" camunda:topic="jube.tool.CaseSummaryGet"><bpmn:documentation>Reads the summary of the case,
        so the facts on record when the request was made are kept with the process.</bpmn:documentation><bpmn:extensionElements><camunda:inputOutput><camunda:inputParameter name="caseId" jube:variable="caseId"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="gatherFailed" attachedToRef="gather"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:serviceTask id="ask" name="Ask for a summary" camunda:type="external" camunda:topic="jube.tool.LlmPrompt"><bpmn:documentation>Sends one request to the language model with the case key value,
        status and priority placed in it, and reads back a summary and an urgency.The model has no tools and sees only
        what the request holds.</ bpmn : documentation><bpmn : extensionElements><camunda : inputOutput><camunda :
        inputParameter name = "prompt">Summarise case [@ caseKeyValue @] for a supervisor.Its status is [@ status @] and
        its priority is [@ priority @].Reply with a JSON object with two names : summary, up to three sentences, and
        urgency, one of low, medium or high. < /
                                       camunda:inputParameter><camunda:inputParameter name="responseFormat">json</camunda:inputParameter><camunda:inputParameter name="responseFields">summary,
        urgency < / camunda:inputParameter><camunda:inputParameter name="caseKeyValue" jube:variable="caseKeyValue"/><camunda:inputParameter name="status" jube:variable="status"/><camunda:inputParameter name="priority" jube:variable="priority"/></camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>
<bpmn:boundaryEvent id="askFailed" attachedToRef="ask"><bpmn:documentation>If this step fails,
        the process takes this route instead of stopping, so the failure is handled rather than left as an incident.</bpmn:documentation><bpmn:errorEventDefinition/></bpmn:boundaryEvent>
<bpmn:exclusiveGateway id="route" name="Urgent?" default="toRecorded"><bpmn:documentation>Decides from the urgency in the answer. High goes to a supervisor, and
        anything else keeps the summary and ends.</ bpmn : documentation></ bpmn : exclusiveGateway>
           <bpmn : userTask id= "review" name = "Read the urgent summary" camunda : candidateGroups=
        "Process Supervisor,Administrator"><bpmn : documentation>The language model judged this case urgent.Open the
        process instance, read the summary under its variables, check it against the case itself before acting on
        it, then press Done.</ bpmn : documentation><bpmn : extensionElements><camunda : properties><camunda : property
        name = "jube.dueBusiness" value = "PT2H" /></ camunda : properties></ bpmn : extensionElements></ bpmn :
        userTask>
           <bpmn : endEvent id= "doneReviewed" name = "Urgent summary read"><bpmn : documentation>A supervisor read the
        urgent summary.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneRecorded" name = "Summary recorded"><bpmn : documentation>The summary is kept with
        the process and nothing more is asked of anyone.</ bpmn : documentation></ bpmn : endEvent>
           <bpmn : endEvent id= "doneNoSummary" name = "No summary could be written"><bpmn : documentation>The language
        model could not be asked or its answer was not accepted, so the process ends without a summary.</bpmn:documentation></bpmn:endEvent>
<bpmn:sequenceFlow id="gatherError" sourceRef="gatherFailed" targetRef="ask"/>
<bpmn:sequenceFlow id="askError" sourceRef="askFailed" targetRef="doneNoSummary"/>
<bpmn:sequenceFlow id="toGather" sourceRef="start" targetRef="gather"/>
<bpmn:sequenceFlow id="toAsk" sourceRef="gather" targetRef="ask"/>
<bpmn:sequenceFlow id="toRoute" sourceRef="ask" targetRef="route"/>
<bpmn:sequenceFlow id="toReview" sourceRef="route" targetRef="review" name="High"><bpmn:conditionExpression xsi:type="bpmn:tFormalExpression">not empty ask_result_urgency and ask_result_urgency eq 'high'</bpmn:conditionExpression></bpmn:sequenceFlow>
<bpmn:sequenceFlow id="toRecorded" sourceRef="route" targetRef="doneRecorded" name="Not high"/>
<bpmn:sequenceFlow id="toReviewed" sourceRef="review" targetRef="doneReviewed"/>
</bpmn:process>
<bpmndi:BPMNDiagram id="case-summary-by-language-model-diagram"><bpmndi:BPMNPlane id="case-summary-by-language-model-plane" bpmnElement="case-summary-by-language-model">
<bpmndi:BPMNShape id="start-shape" bpmnElement="start"><dc:Bounds x="117" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gather-shape" bpmnElement="gather"><dc:Bounds x="255" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="gatherFailed-shape" bpmnElement="gatherFailed"><dc:Bounds x="273" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="ask-shape" bpmnElement="ask"><dc:Bounds x="425" y="190" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="askFailed-shape" bpmnElement="askFailed"><dc:Bounds x="443" y="252" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="route-shape" bpmnElement="route" isMarkerVisible="true"><dc:Bounds x="620" y="205" width="50" height="50"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="review-shape" bpmnElement="review"><dc:Bounds x="765" y="70" width="100" height="80"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneReviewed-shape" bpmnElement="doneReviewed"><dc:Bounds x="967" y="92" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneRecorded-shape" bpmnElement="doneRecorded"><dc:Bounds x="797" y="212" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNShape id="doneNoSummary-shape" bpmnElement="doneNoSummary"><dc:Bounds x="797" y="332" width="36" height="36"/></bpmndi:BPMNShape>
<bpmndi:BPMNEdge id="gatherError-edge" bpmnElement="gatherError"><di:waypoint x="291" y="288"/><di:waypoint x="291" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="askError-edge" bpmnElement="askError"><di:waypoint x="461" y="288"/><di:waypoint x="461" y="350"/><di:waypoint x="797" y="350"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toGather-edge" bpmnElement="toGather"><di:waypoint x="153" y="230"/><di:waypoint x="255" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toAsk-edge" bpmnElement="toAsk"><di:waypoint x="355" y="230"/><di:waypoint x="425" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRoute-edge" bpmnElement="toRoute"><di:waypoint x="525" y="230"/><di:waypoint x="620" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReview-edge" bpmnElement="toReview"><di:waypoint x="670" y="230"/><di:waypoint x="717" y="230"/><di:waypoint x="717" y="110"/><di:waypoint x="765" y="110"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toRecorded-edge" bpmnElement="toRecorded"><di:waypoint x="670" y="230"/><di:waypoint x="797" y="230"/></bpmndi:BPMNEdge>
<bpmndi:BPMNEdge id="toReviewed-edge" bpmnElement="toReviewed"><di:waypoint x="865" y="110"/><di:waypoint x="967" y="110"/></bpmndi:BPMNEdge>
</bpmndi:BPMNPlane></bpmndi:BPMNDiagram>
</bpmn:definitions>$jube_default_process$, '06f4fea3bfec81405a68d8409270f19b15b2b98f950d40f81af7c9c76b8aa3ed', 4, 90,
        '["jube.tool.CaseSummaryGet","jube.tool.LlmPrompt"]', '[]', '[]', 'Administrator', 25, now() at time zone 'utc',
        'Administrator', 0) ON CONFLICT ("KindId", "Key") DO NOTHING;

